/// Win32 Hotkey Service using win-hotkeys crate
/// 
/// Replaces manual Win32 API implementation with battle-tested library
/// that has built-in message loop handling.

use std::sync::{Arc, Mutex};
use std::sync::atomic::{AtomicBool, Ordering};
use std::collections::HashMap;
use std::thread;
use std::time::{Duration, Instant};
use crossbeam_channel::{unbounded, Sender, Receiver};
use win_hotkeys::{HotkeyManager, VKey};

/// Commands gửi đến manager thread
#[derive(Debug)]
enum ManagerCommand {
    Register {
        name: String,
        trigger_key: VKey,
        mod_keys: Vec<VKey>,
    },
    StartEventLoop, // Signal to start event loop
    Shutdown,
}

/// Events từ hotkey manager
#[derive(Clone, Debug)]
pub enum HotkeyEvent {
    Triggered(String), // hotkey name
    Registered { name: String, id: i32 },
    Error(String),
}

/// Service wrapper cho win-hotkeys
pub struct HotkeyService {
    command_tx: Sender<ManagerCommand>,
    event_tx: Sender<HotkeyEvent>,
    event_rx: Arc<Mutex<Receiver<HotkeyEvent>>>,
    registered_hotkeys: Arc<Mutex<HashMap<String, i32>>>, // name -> hotkey_id
    callback: Arc<Mutex<Option<Box<dyn Fn(String) + Send + Sync>>>>,
    event_loop_start_scheduled: Arc<AtomicBool>,
}

impl HotkeyService {
    pub fn new() -> Self {
        log::info!("🔥 HOTKEY_SERVICE: Creating with win-hotkeys crate (with message loop)");
        
        let (command_tx, command_rx) = unbounded();
        let (event_tx, event_rx) = unbounded();
        
        let service = Self {
            command_tx,
            event_tx: event_tx.clone(),
            event_rx: Arc::new(Mutex::new(event_rx)),
            registered_hotkeys: Arc::new(Mutex::new(HashMap::new())),
            callback: Arc::new(Mutex::new(None)),
            event_loop_start_scheduled: Arc::new(AtomicBool::new(false)),
        };
        
        // Start manager thread (SINGLE thread cho tất cả hotkeys)
        Self::start_manager_thread(command_rx, event_tx);
        
        // Start event processor thread
        service.start_event_processor();
        
        service
    }
    
    /// Start manager thread - CRITICAL: Only ONE instance!
    fn start_manager_thread(
        command_rx: Receiver<ManagerCommand>,
        event_tx: Sender<HotkeyEvent>,
    ) {
        thread::spawn(move || {
            log::info!("🔁 MANAGER_THREAD: Starting (single instance for all hotkeys)");
            
            let mut manager = HotkeyManager::<()>::new();
            
            // Wait for registration commands (NO timeout - wait for StartEventLoop signal)
            log::info!("⏳ MANAGER_THREAD: Waiting for registration commands...");
            
            loop {
                match command_rx.recv() {
                    Ok(ManagerCommand::Register { name, trigger_key, mod_keys }) => {
                        log::info!("📝 MANAGER_THREAD: Registering '{}'", name);
                        
                        let event_tx_clone = event_tx.clone();
                        let name_clone = name.clone();
                        
                        match manager.register_hotkey(trigger_key, &mod_keys, move || {
                            log::info!("🔥 HOTKEY: '{}' triggered!", name_clone);
                            let _ = event_tx_clone.send(HotkeyEvent::Triggered(name_clone.clone()));
                        }) {
                            Ok(hotkey_id) => {
                                log::info!("✅ MANAGER_THREAD: '{}' registered (id={})", name, hotkey_id);
                                let _ = event_tx.send(HotkeyEvent::Registered { name, id: hotkey_id });
                            }
                            Err(e) => {
                                log::error!("❌ MANAGER_THREAD: Failed to register '{}': {:?}", name, e);
                                let _ = event_tx.send(HotkeyEvent::Error(format!("Register failed: {:?}", e)));
                            }
                        }
                    }
                    Ok(ManagerCommand::StartEventLoop) => {
                        log::info!("✅ MANAGER_THREAD: StartEventLoop signal received!");
                        break;
                    }
                    Ok(ManagerCommand::Shutdown) => {
                        log::info!("🛑 MANAGER_THREAD: Shutdown requested before event loop");
                        return;
                    }
                    Err(_) => {
                        log::error!("❌ MANAGER_THREAD: Command channel closed unexpectedly");
                        return;
                    }
                }
            }
            
            log::info!("🔁 MANAGER_THREAD: Starting event loop (blocking)...");
            manager.event_loop();
            log::info!("🛑 MANAGER_THREAD: Event loop stopped");
        });
    }
    
    /// Set callback được gọi khi hotkey triggered
    pub fn set_callback<F>(&self, callback: F)
    where
        F: Fn(String) + Send + Sync + 'static,
    {
        if let Ok(mut cb) = self.callback.lock() {
            *cb = Some(Box::new(callback));
            log::info!("📞 HOTKEY_SERVICE: Callback registered");
        }
    }
    
    /// Register hotkey
    /// 
    /// Supports: "Ctrl+T", "F5", "Ctrl+Shift+P"
    pub fn register(&self, name: &str, shortcut: &str) -> Result<(), String> {
        log::info!("📝 HOTKEY_SERVICE: Registering '{}' = '{}'", name, shortcut);
        
        // Parse shortcut
        let (trigger_key, mod_keys) = Self::parse_shortcut(shortcut)?;
        
        // Send command to manager thread
        self.command_tx
            .send(ManagerCommand::Register {
                name: name.to_string(),
                trigger_key,
                mod_keys,
            })
            .map_err(|e| format!("Failed to send register command: {}", e))?;
        
        log::info!("✅ HOTKEY_SERVICE: '{}' command sent to manager thread", name);
        
        // Auto-start event loop after delay (ONLY ONCE)
        if !self.event_loop_start_scheduled.swap(true, Ordering::SeqCst) {
            log::info!("⏰ HOTKEY_SERVICE: Scheduling auto-start of event loop (200ms)");
            let command_tx = self.command_tx.clone();
            thread::spawn(move || {
                thread::sleep(Duration::from_millis(200));
                log::info!("⏰ AUTO_START: Sending StartEventLoop signal");
                let _ = command_tx.send(ManagerCommand::StartEventLoop);
            });
        }
        
        Ok(())
    }
    
    /// Unregister hotkey (Note: win-hotkeys doesn't support runtime unregister easily)
    pub fn unregister(&self, name: &str) -> Result<(), String> {
        log::warn!("⚠️  HOTKEY_SERVICE: Unregister not fully supported in win-hotkeys");
        log::warn!("    Hotkey '{}' will remain active until app restart", name);
        
        if let Ok(mut hotkeys) = self.registered_hotkeys.lock() {
            hotkeys.remove(name);
        }
        
        Ok(())
    }
    
    /// Start event processor thread
    fn start_event_processor(&self) {
        let event_rx = self.event_rx.clone();
        let callback = self.callback.clone();
        let registered_hotkeys = self.registered_hotkeys.clone();
        
        thread::spawn(move || {
            log::info!("🎯 EVENT_PROCESSOR: Started");
            
            loop {
                if let Ok(rx) = event_rx.lock() {
                    match rx.recv() {
                        Ok(HotkeyEvent::Triggered(name)) => {
                            log::info!("📨 EVENT_PROCESSOR: Received trigger for '{}'", name);
                            
                            if let Ok(cb) = callback.lock() {
                                if let Some(ref f) = *cb {
                                    f(name);
                                }
                            }
                        }
                        Ok(HotkeyEvent::Registered { name, id }) => {
                            log::info!("📨 EVENT_PROCESSOR: Hotkey '{}' registered with id={}", name, id);
                            
                            if let Ok(mut hotkeys) = registered_hotkeys.lock() {
                                hotkeys.insert(name, id);
                            }
                        }
                        Ok(HotkeyEvent::Error(msg)) => {
                            log::error!("❌ EVENT_PROCESSOR: Error - {}", msg);
                        }
                        Err(_) => {
                            log::info!("🛑 EVENT_PROCESSOR: Channel closed, exiting");
                            break;
                        }
                    }
                }
            }
        });
    }
    
    /// Parse shortcut string → (trigger_key, modifiers)
    fn parse_shortcut(shortcut: &str) -> Result<(VKey, Vec<VKey>), String> {
        let parts: Vec<&str> = shortcut.split('+').map(|s| s.trim()).collect();
        
        if parts.is_empty() {
            return Err("Empty shortcut".to_string());
        }
        
        let mut modifiers = Vec::new();
        let mut main_key = None;
        
        for part in parts {
            let lower = part.to_lowercase();
            
            match lower.as_str() {
                // Modifiers
                "ctrl" | "control" | "commandorcontrol" => modifiers.push(VKey::Control),
                "shift" => modifiers.push(VKey::Shift),
                "alt" | "menu" => modifiers.push(VKey::Menu),
                "win" | "windows" | "super" => modifiers.push(VKey::LWin),
                
                // Main key
                _ => {
                    if main_key.is_some() {
                        return Err(format!("Multiple main keys found"));
                    }
                    main_key = Some(Self::parse_vkey(part)?);
                }
            }
        }
        
        let key = main_key.ok_or_else(|| "No main key found".to_string())?;
        
        Ok((key, modifiers))
    }
    
    /// Parse key name → VKey
    fn parse_vkey(key_name: &str) -> Result<VKey, String> {
        let lower = key_name.to_lowercase();
        
        // Parse "Phím XXX" format (học từ 11old) - Media keys & special VK codes
        if lower.starts_with("phím ") {
            let vk_str = &lower[5..].trim(); // Remove "phím "
            if let Ok(vk_code) = vk_str.parse::<u16>() {
                log::info!("🔑 PARSE: 'Phím {}' → VK code {}", vk_code, vk_code);
                return Ok(VKey::from_vk_code(vk_code));
            } else {
                return Err(format!("Invalid VK code format: {}", key_name));
            }
        }
        
        // Function keys
        if lower.starts_with('f') && lower.len() <= 3 {
            if let Ok(num) = lower[1..].parse::<u8>() {
                return match num {
                    1 => Ok(VKey::F1),
                    2 => Ok(VKey::F2),
                    3 => Ok(VKey::F3),
                    4 => Ok(VKey::F4),
                    5 => Ok(VKey::F5),
                    6 => Ok(VKey::F6),
                    7 => Ok(VKey::F7),
                    8 => Ok(VKey::F8),
                    9 => Ok(VKey::F9),
                    10 => Ok(VKey::F10),
                    11 => Ok(VKey::F11),
                    12 => Ok(VKey::F12),
                    _ => Err(format!("Unsupported function key: F{}", num)),
                };
            }
        }
        
        // Letters
        if lower.len() == 1 {
            let ch = lower.chars().next().unwrap();
            if ch.is_alphabetic() {
                return Ok(match ch {
                    'a' => VKey::A, 'b' => VKey::B, 'c' => VKey::C, 'd' => VKey::D,
                    'e' => VKey::E, 'f' => VKey::F, 'g' => VKey::G, 'h' => VKey::H,
                    'i' => VKey::I, 'j' => VKey::J, 'k' => VKey::K, 'l' => VKey::L,
                    'm' => VKey::M, 'n' => VKey::N, 'o' => VKey::O, 'p' => VKey::P,
                    'q' => VKey::Q, 'r' => VKey::R, 's' => VKey::S, 't' => VKey::T,
                    'u' => VKey::U, 'v' => VKey::V, 'w' => VKey::W, 'x' => VKey::X,
                    'y' => VKey::Y, 'z' => VKey::Z,
                    _ => return Err(format!("Invalid letter: {}", ch)),
                });
            }
        }
        
        // Special keys
        match lower.as_str() {
            "space" | " " => Ok(VKey::Space),
            "enter" | "return" => Ok(VKey::Return),
            "escape" | "esc" => Ok(VKey::Escape),
            "tab" => Ok(VKey::Tab),
            "backspace" => Ok(VKey::Back),
            "delete" | "del" => Ok(VKey::Delete),
            
            // Media keys (common names - học từ 11old)
            "volumemute" | "volume_mute" => Ok(VKey::from_vk_code(173)), // VK_VOLUME_MUTE
            "volumedown" | "volume_down" => Ok(VKey::from_vk_code(174)), // VK_VOLUME_DOWN
            "volumeup" | "volume_up" => Ok(VKey::from_vk_code(175)),     // VK_VOLUME_UP
            "medianext" | "media_next" => Ok(VKey::from_vk_code(176)),   // VK_MEDIA_NEXT_TRACK
            "mediaprev" | "media_prev" => Ok(VKey::from_vk_code(177)),   // VK_MEDIA_PREV_TRACK
            "mediastop" | "media_stop" => Ok(VKey::from_vk_code(178)),   // VK_MEDIA_STOP
            "mediaplay" | "media_play" => Ok(VKey::from_vk_code(179)),   // VK_MEDIA_PLAY_PAUSE
            
            _ => Err(format!("Unknown key: {}", key_name)),
        }
    }
}

impl Default for HotkeyService {
    fn default() -> Self {
        Self::new()
    }
}

// Thread-safe markers
unsafe impl Send for HotkeyService {}
unsafe impl Sync for HotkeyService {}
