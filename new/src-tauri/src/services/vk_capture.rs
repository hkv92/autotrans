/// VK Capture Service - Low-Level Keyboard Hook
/// 
/// Purpose: Capture VK codes (media keys, special keys) that JavaScript KeyboardEvent cannot detect
/// Uses: willhook crate for Windows low-level keyboard hook
/// 
/// Architecture:
/// - Start/stop hook on demand (battery efficient)
/// - Emit events to Tauri frontend via app.emit()
/// - Format VK codes như 11old: "Phím XXX"
/// - Thread-safe with Arc<Mutex<>>

use std::sync::{Arc, Mutex};
use std::sync::atomic::{AtomicBool, Ordering};
use std::thread;
use std::time::Duration;
use tauri::{AppHandle, Emitter};
use willhook::{keyboard_hook, Hook};
use willhook::hook::event::{InputEvent, KeyPress};

#[cfg(target_os = "windows")]
use windows::Win32::UI::Input::KeyboardAndMouse::GetAsyncKeyState;

/// VK Capture Service
pub struct VKCaptureService {
    /// Low-level keyboard hook (None when not capturing)
    hook: Arc<Mutex<Option<Hook>>>,
    
    /// Capture state flag (atomic for thread-safe read)
    is_capturing: Arc<AtomicBool>,
    
    /// App handle for event emission (stored during start)
    app: Arc<Mutex<Option<AppHandle>>>,
}

impl VKCaptureService {
    /// Create new VK capture service (hook not started yet)
    pub fn new() -> Self {
        log::info!("🔑 VK_CAPTURE: Service created (hook inactive)");
        
        Self {
            hook: Arc::new(Mutex::new(None)),
            is_capturing: Arc::new(AtomicBool::new(false)),
            app: Arc::new(Mutex::new(None)),
        }
    }
    
    /// Start VK capture hook
    /// 
    /// - Installs low-level keyboard hook
    /// - Emits "vk-key-captured" events to frontend
    /// - Returns error if hook already active or setup fails
    pub fn start_capture(&self, app: AppHandle) -> Result<(), String> {
        // Check if already capturing
        if self.is_capturing.load(Ordering::SeqCst) {
            log::warn!("🔑 VK_CAPTURE: Already capturing, ignoring start request");
            return Err("VK capture already active".to_string());
        }
        
        log::info!("🔑 VK_CAPTURE: Starting keyboard hook...");
        
        // Store app handle for event emission
        {
            let mut app_guard = self.app.lock().map_err(|e| format!("Lock error: {}", e))?;
            *app_guard = Some(app.clone());
        }
        
        // Create keyboard hook
        let hook = keyboard_hook().ok_or("Failed to create keyboard hook")?;
        
        // Store hook
        {
            let mut hook_guard = self.hook.lock().map_err(|e| format!("Lock error: {}", e))?;
            *hook_guard = Some(hook);
        }
        
        // Set capturing flag
        self.is_capturing.store(true, Ordering::SeqCst);
        
        // Start event polling thread
        let hook_clone = self.hook.clone();
        let app_clone = self.app.clone();
        let is_capturing = self.is_capturing.clone();
        
        thread::spawn(move || {
            log::info!("🔑 VK_CAPTURE: Event polling thread started");
            
            while is_capturing.load(Ordering::SeqCst) {
                // Try to receive event
                if let Ok(hook_guard) = hook_clone.lock() {
                    if let Some(ref hook) = *hook_guard {
                        match hook.try_recv() {
                            Ok(input_event) => {
                                // Process keyboard events only
                                if let InputEvent::Keyboard(kbd_event) = input_event {
                                    // Only process key down events for main keys
                                    if matches!(kbd_event.pressed, KeyPress::Down(_)) {
                                        // Extract VK code
                                        let vk_code = if let Some(key) = kbd_event.key {
                                            keyboard_key_to_vk(key)
                                        } else {
                                            continue; // Skip if no key info
                                        };
                                        
                                        log::debug!("🔑 VK_CAPTURE: Key down - VK_{:X} ({})", vk_code, vk_code);
                                        
                                        // Skip if this is just a modifier key press
                                        if is_modifier_key(vk_code) {
                                            log::debug!("🔑 VK_CAPTURE: Skipping modifier-only key: {}", vk_code);
                                            continue;
                                        }
                                        
                                        // Main key pressed - check modifier state using Windows API
                                        let modifiers = get_pressed_modifiers();
                                        let shortcut = build_shortcut_string(&modifiers, vk_code);
                                        let readable_name = get_readable_name(vk_code);
                                        
                                        log::info!("🔑 VK_CAPTURE: Captured '{}' (modifiers: {:?}, key: {})", 
                                                   shortcut, modifiers, vk_code);
                                        
                                        // Emit event to frontend
                                        if let Ok(app_guard) = app_clone.lock() {
                                            if let Some(ref app) = *app_guard {
                                                let payload = serde_json::json!({
                                                    "vk_code": vk_code,
                                                    "key_name": shortcut,
                                                    "readable_name": readable_name,
                                                    "timestamp": chrono::Utc::now().timestamp_millis(),
                                                });
                                                
                                                if let Err(e) = app.emit("vk-key-captured", payload) {
                                                    log::error!("🔑 VK_CAPTURE: Failed to emit event: {}", e);
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                            Err(_) => {
                                // No events available, sleep briefly
                                thread::sleep(Duration::from_millis(10));
                            }
                        }
                    }
                }
                
                // Small sleep to avoid busy loop
                thread::sleep(Duration::from_millis(1));
            }
            
            log::info!("🔑 VK_CAPTURE: Event polling thread stopped");
        });
        
        log::info!("✅ VK_CAPTURE: Hook started successfully");
        Ok(())
    }
    
    /// Stop VK capture hook
    /// 
    /// - Uninstalls low-level keyboard hook
    /// - Cleans up resources
    /// - Safe to call even if not capturing
    pub fn stop_capture(&self) -> Result<(), String> {
        if !self.is_capturing.load(Ordering::SeqCst) {
            log::debug!("🔑 VK_CAPTURE: Not capturing, ignoring stop request");
            return Ok(());
        }
        
        log::info!("🔑 VK_CAPTURE: Stopping keyboard hook...");
        
        // Remove hook
        {
            let mut hook_guard = self.hook.lock().map_err(|e| format!("Lock error: {}", e))?;
            *hook_guard = None; // Drop hook (automatic unhook)
        }
        
        // Clear app handle
        {
            let mut app_guard = self.app.lock().map_err(|e| format!("Lock error: {}", e))?;
            *app_guard = None;
        }
        
        self.is_capturing.store(false, Ordering::SeqCst);
        
        log::info!("✅ VK_CAPTURE: Hook stopped successfully");
        Ok(())
    }
    
    /// Check if currently capturing
    pub fn is_capturing(&self) -> bool {
        self.is_capturing.load(Ordering::SeqCst)
    }
}

impl Default for VKCaptureService {
    fn default() -> Self {
        Self::new()
    }
}

impl Drop for VKCaptureService {
    fn drop(&mut self) {
        // Ensure hook is stopped when service is dropped
        if self.is_capturing.load(Ordering::SeqCst) {
            log::info!("🔑 VK_CAPTURE: Service dropping, stopping hook...");
            let _ = self.stop_capture();
        }
    }
}

// ══════════════════════════════════════════════════════════════════
// VK CODE CONVERSION - Convert willhook KeyboardKey to VK code
// ══════════════════════════════════════════════════════════════════

/// Convert KeyboardKey enum to VK code
fn keyboard_key_to_vk(key: willhook::hook::event::KeyboardKey) -> i32 {
    use willhook::hook::event::KeyboardKey::*;
    
    match key {
        // Letters A-Z
        A => 0x41, B => 0x42, C => 0x43, D => 0x44, E => 0x45,
        F => 0x46, G => 0x47, H => 0x48, I => 0x49, J => 0x4A,
        K => 0x4B, L => 0x4C, M => 0x4D, N => 0x4E, O => 0x4F,
        P => 0x50, Q => 0x51, R => 0x52, S => 0x53, T => 0x54,
        U => 0x55, V => 0x56, W => 0x57, X => 0x58, Y => 0x59,
        Z => 0x5A,
        
        // Numbers 0-9
        Number0 => 0x30, Number1 => 0x31, Number2 => 0x32, Number3 => 0x33, Number4 => 0x34,
        Number5 => 0x35, Number6 => 0x36, Number7 => 0x37, Number8 => 0x38, Number9 => 0x39,
        
        // Function keys
        F1 => 0x70, F2 => 0x71, F3 => 0x72, F4 => 0x73,
        F5 => 0x74, F6 => 0x75, F7 => 0x76, F8 => 0x77,
        F9 => 0x78, F10 => 0x79, F11 => 0x7A, F12 => 0x7B,
        F13 => 0x7C, F14 => 0x7D, F15 => 0x7E, F16 => 0x7F,
        F17 => 0x80, F18 => 0x81, F19 => 0x82, F20 => 0x83,
        F21 => 0x84, F22 => 0x85, F23 => 0x86, F24 => 0x87,
        
        // Modifiers
        LeftShift => 0xA0, RightShift => 0xA1,
        LeftControl => 0xA2, RightControl => 0xA3,
        LeftAlt => 0xA4, RightAlt => 0xA5,
        LeftWindows => 0x5B, RightWindows => 0x5C,
        
        // Special keys
        BackSpace => 0x08, Tab => 0x09, Enter => 0x0D, Escape => 0x1B, Space => 0x20,
        PageUp => 0x21, PageDown => 0x22, Home => 0x24,
        ArrowLeft => 0x25, ArrowUp => 0x26, ArrowRight => 0x27, ArrowDown => 0x28,
        Print => 0x2A, PrintScreen => 0x2C, Insert => 0x2D, Delete => 0x2E,
        
        // Numpad
        Numpad0 => 0x60, Numpad1 => 0x61, Numpad2 => 0x62, Numpad3 => 0x63, Numpad4 => 0x64,
        Numpad5 => 0x65, Numpad6 => 0x66, Numpad7 => 0x67, Numpad8 => 0x68, Numpad9 => 0x69,
        Multiply => 0x6A, Add => 0x6B, Separator => 0x6C, Subtract => 0x6D, Decimal => 0x6E, Divide => 0x6F,
        
        // Lock keys
        NumLock => 0x90, ScrollLock => 0x91, CapsLock => 0x14,
        
        // Punctuation
        Comma => 0xBC, Period => 0xBE, Slash => 0xBF, SemiColon => 0xBA,
        Apostrophe => 0xDE, LeftBrace => 0xDB, BackwardSlash => 0xDC,
        RightBrace => 0xDD, Grave => 0xC0,
        
        // Other - contains raw VK code (THIS IS THE KEY ONE for media keys!)
        Other(vk) => vk as i32,
        
        // Invalid
        InvalidKeyCodeReceived => 0,
    }
}

// ══════════════════════════════════════════════════════════════════
// MODIFIER KEY HELPERS
// ══════════════════════════════════════════════════════════════════

/// Check if VK code is a modifier key
fn is_modifier_key(vk_code: i32) -> bool {
    matches!(vk_code,
        0xA0 | 0xA1 | // Left/Right Shift
        0xA2 | 0xA3 | // Left/Right Ctrl
        0xA4 | 0xA5 | // Left/Right Alt
        0x5B | 0x5C   // Left/Right Win
    )
}

/// Get currently pressed modifiers using Windows API GetAsyncKeyState
/// 
/// This is more reliable than tracking key events because it checks
/// the actual state at the moment the main key is pressed.
#[cfg(target_os = "windows")]
fn get_pressed_modifiers() -> std::collections::HashSet<i32> {
    use std::collections::HashSet;
    let mut modifiers = HashSet::new();
    
    unsafe {
        // Check Ctrl (both left and right)
        if GetAsyncKeyState(0xA2) as u16 & 0x8000 != 0 || GetAsyncKeyState(0xA3) as u16 & 0x8000 != 0 {
            modifiers.insert(0xA2); // Use left Ctrl as representative
        }
        
        // Check Shift (both left and right)
        if GetAsyncKeyState(0xA0) as u16 & 0x8000 != 0 || GetAsyncKeyState(0xA1) as u16 & 0x8000 != 0 {
            modifiers.insert(0xA0); // Use left Shift as representative
        }
        
        // Check Alt (both left and right)
        if GetAsyncKeyState(0xA4) as u16 & 0x8000 != 0 || GetAsyncKeyState(0xA5) as u16 & 0x8000 != 0 {
            modifiers.insert(0xA4); // Use left Alt as representative
        }
        
        // Check Win (both left and right)
        if GetAsyncKeyState(0x5B) as u16 & 0x8000 != 0 || GetAsyncKeyState(0x5C) as u16 & 0x8000 != 0 {
            modifiers.insert(0x5B); // Use left Win as representative
        }
    }
    
    modifiers
}

#[cfg(not(target_os = "windows"))]
fn get_pressed_modifiers() -> std::collections::HashSet<i32> {
    std::collections::HashSet::new()
}

/// Build shortcut string from modifiers + main key
/// 
/// Examples:
/// - No modifiers + T → "T" (single key)
/// - Ctrl + T → "Ctrl+T"
/// - Ctrl + Shift + T → "Ctrl+Shift+T"
/// - Phím 173 (media key) → "Phím 173"
fn build_shortcut_string(modifiers: &std::collections::HashSet<i32>, main_key_vk: i32) -> String {
    let mut parts = Vec::new();
    
    // Add modifiers in consistent order: Ctrl, Shift, Alt, Win
    if modifiers.contains(&0xA2) || modifiers.contains(&0xA3) {
        parts.push("Ctrl");
    }
    if modifiers.contains(&0xA0) || modifiers.contains(&0xA1) {
        parts.push("Shift");
    }
    if modifiers.contains(&0xA4) || modifiers.contains(&0xA5) {
        parts.push("Alt");
    }
    if modifiers.contains(&0x5B) || modifiers.contains(&0x5C) {
        parts.push("Win");
    }
    
    // Add main key
    let main_key = format_main_key(main_key_vk);
    parts.push(&main_key);
    
    parts.join("+")
}

/// Format main key (not modifier) for display
/// 
/// Returns human-readable name for common keys, "Phím XXX" for special keys
fn format_main_key(vk_code: i32) -> String {
    match vk_code {
        // Letters A-Z
        0x41..=0x5A => {
            let letter = char::from_u32(vk_code as u32).unwrap_or('?');
            letter.to_string()
        }
        
        // Numbers 0-9
        0x30..=0x39 => {
            let num = vk_code - 0x30;
            num.to_string()
        }
        
        // Function keys F1-F12
        0x70..=0x7B => {
            let num = vk_code - 0x70 + 1;
            format!("F{}", num)
        }
        
        // Common keys
        0x20 => "Space".to_string(),
        0x0D => "Enter".to_string(),
        0x1B => "Esc".to_string(),
        0x09 => "Tab".to_string(),
        0x08 => "Backspace".to_string(),
        0x2E => "Delete".to_string(),
        
        // Arrow keys
        0x25 => "Left".to_string(),
        0x26 => "Up".to_string(),
        0x27 => "Right".to_string(),
        0x28 => "Down".to_string(),
        
        // Special keys → Use "Phím XXX" format like 11old
        _ => format!("Phím {}", vk_code),
    }
}

// ══════════════════════════════════════════════════════════════════
// VK CODE FORMATTING - Học từ 11old's LowLevelKeyboardHook.cs
// ══════════════════════════════════════════════════════════════════

/// Format VK code theo format "Phím XXX" như 11old
/// 
/// Tất cả VK codes đều format thành "Phím XXX" để:
/// - Consistent với 11old
/// - Backend (hotkey_winhotkeys.rs) parse được
/// - User có thể copy-paste từ 11old
fn format_vk_code(vk_code: i32) -> String {
    format!("Phím {}", vk_code)
}

/// Get readable name for common VK codes (for display only)
/// 
/// Returns human-readable description for known keys
/// Used in UI tooltip/helper text, NOT for storage
fn get_readable_name(vk_code: i32) -> String {
    match vk_code {
        // Media Keys - VK 173-183
        0xAD => "Volume Mute".to_string(),       // VK 173
        0xAE => "Volume Down".to_string(),       // VK 174
        0xAF => "Volume Up".to_string(),         // VK 175
        0xB0 => "Media Next Track".to_string(),  // VK 176
        0xB1 => "Media Prev Track".to_string(),  // VK 177
        0xB2 => "Media Stop".to_string(),        // VK 178
        0xB3 => "Media Play/Pause".to_string(),  // VK 179
        0xB4 => "Launch Mail".to_string(),       // VK 180
        0xB5 => "Launch Media".to_string(),      // VK 181
        0xB6 => "Launch App1".to_string(),       // VK 182
        0xB7 => "Launch App2".to_string(),       // VK 183
        
        // Browser Keys - VK 166-172
        0xA6 => "Browser Back".to_string(),      // VK 166
        0xA7 => "Browser Forward".to_string(),   // VK 167
        0xA8 => "Browser Refresh".to_string(),   // VK 168
        0xA9 => "Browser Stop".to_string(),      // VK 169
        0xAA => "Browser Search".to_string(),    // VK 170
        0xAB => "Browser Favorites".to_string(), // VK 171
        0xAC => "Browser Home".to_string(),      // VK 172
        
        // Special Keys
        0xFF => "Function Key".to_string(),      // VK 255
        0x5D => "Context Menu".to_string(),      // VK 93
        0x5F => "Sleep".to_string(),             // VK 95
        
        // Function Keys - VK 112-123 (F1-F12)
        0x70..=0x7B => format!("F{}", vk_code - 0x70 + 1),
        
        // Letters - VK 65-90 (A-Z)
        0x41..=0x5A => {
            let letter = char::from_u32(vk_code as u32).unwrap_or('?');
            format!("Letter {}", letter)
        },
        
        // Numbers - VK 48-57 (0-9)
        0x30..=0x39 => format!("Number {}", vk_code - 0x30),
        
        // Numpad - VK 96-105 (Numpad 0-9)
        0x60..=0x69 => format!("Numpad {}", vk_code - 0x60),
        
        // Modifiers
        0x10 => "Shift".to_string(),
        0x11 => "Ctrl".to_string(),
        0x12 => "Alt".to_string(),
        0x5B => "Left Win".to_string(),
        0x5C => "Right Win".to_string(),
        
        // Common keys
        0x0D => "Enter".to_string(),
        0x1B => "Escape".to_string(),
        0x20 => "Space".to_string(),
        0x08 => "Backspace".to_string(),
        0x09 => "Tab".to_string(),
        0x2E => "Delete".to_string(),
        
        // Arrow keys
        0x25 => "Left Arrow".to_string(),
        0x26 => "Up Arrow".to_string(),
        0x27 => "Right Arrow".to_string(),
        0x28 => "Down Arrow".to_string(),
        
        // Unknown/Special
        _ => format!("VK Code {}", vk_code),
    }
}

// Thread-safe markers
unsafe impl Send for VKCaptureService {}
unsafe impl Sync for VKCaptureService {}

#[cfg(test)]
mod tests {
    use super::*;
    
    #[test]
    fn test_format_vk_code() {
        assert_eq!(format_vk_code(173), "Phím 173");
        assert_eq!(format_vk_code(255), "Phím 255");
        assert_eq!(format_vk_code(93), "Phím 93");
    }
    
    #[test]
    fn test_readable_names() {
        assert_eq!(get_readable_name(0xAD), "Volume Mute");
        assert_eq!(get_readable_name(0xAE), "Volume Down");
        assert_eq!(get_readable_name(0xAF), "Volume Up");
        assert_eq!(get_readable_name(0xB0), "Media Next Track");
    }
    
    #[test]
    fn test_service_creation() {
        let service = VKCaptureService::new();
        assert!(!service.is_capturing());
    }
}
