/// Win32 Hotkey System - Smart Hotkey Manager
/// Học từ: 11old\Services\Hotkeys\SmartPureHotkeyService.cs
///
/// Core logic: Session-based pattern matching với double-press detection
/// 
/// Architecture:
/// 1. Low-level hook captures ALL keystrokes
/// 2. Manager tracks current session (keys pressed)
/// 3. Analyze pattern on each key down
/// 4. Match against registered shortcuts
/// 5. Fire callback when matched

use std::collections::{HashMap, HashSet};
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};

use super::hook::LowLevelKeyboardHook;
use super::types::ShortcutInfo;
use super::pattern;

// ══════════════════════════════════════════════════════════════════
// SMART HOTKEY MANAGER
// ══════════════════════════════════════════════════════════════════

/// Smart hotkey manager với session-based detection
/// 
/// Học từ 11old: SmartPureHotkeyService.cs
/// - Session management: Track keys in current session
/// - Double-press detection: 500ms timeout window
/// - Smart pattern matching: Ctrl+T == T+Ctrl
/// - Pause/Resume: Disable matching khi capture hotkey
pub struct SmartHotkeyManager {
    /// Low-level keyboard hook
    hook: LowLevelKeyboardHook,
    
    /// Session state (học từ 11old)
    current_keys: Arc<Mutex<HashSet<i32>>>,
    key_press_times: Arc<Mutex<HashMap<i32, Instant>>>,
    key_press_count: Arc<Mutex<HashMap<i32, u32>>>,
    has_started_session: Arc<Mutex<bool>>,
    session_start_time: Arc<Mutex<Instant>>,
    
    /// Double-press detection (học từ 11old)
    last_key_press_time: Arc<Mutex<HashMap<i32, Instant>>>,
    last_key_release_time: Arc<Mutex<HashMap<i32, Instant>>>,
    double_press_timeout: Duration,
    
    /// Registered shortcuts
    registered_shortcuts: Arc<Mutex<HashMap<String, ShortcutInfo>>>,
    
    /// Pause/Resume (học từ 11old)
    is_paused: Arc<Mutex<bool>>,
    
    /// Event callback
    on_hotkey_pressed: Arc<Mutex<Option<Box<dyn Fn(String) + Send + Sync>>>>,
    
    /// Statistics (học từ 11old)
    total_key_events: Arc<Mutex<u64>>,
    total_matches: Arc<Mutex<u64>>,
}

impl SmartHotkeyManager {
    /// Create new manager instance
    pub fn new() -> Self {
        log::info!("🧠 MANAGER: Creating SmartHotkeyManager");
        
        Self {
            hook: LowLevelKeyboardHook::new(),
            current_keys: Arc::new(Mutex::new(HashSet::new())),
            key_press_times: Arc::new(Mutex::new(HashMap::new())),
            key_press_count: Arc::new(Mutex::new(HashMap::new())),
            has_started_session: Arc::new(Mutex::new(false)),
            session_start_time: Arc::new(Mutex::new(Instant::now())),
            last_key_press_time: Arc::new(Mutex::new(HashMap::new())),
            last_key_release_time: Arc::new(Mutex::new(HashMap::new())),
            double_press_timeout: Duration::from_millis(500),
            registered_shortcuts: Arc::new(Mutex::new(HashMap::new())),
            is_paused: Arc::new(Mutex::new(false)),
            on_hotkey_pressed: Arc::new(Mutex::new(None)),
            total_key_events: Arc::new(Mutex::new(0)),
            total_matches: Arc::new(Mutex::new(0)),
        }
    }
    
    /// Start manager - Install hook và begin listening
    pub fn start(&mut self) -> Result<(), String> {
        log::info!("🚀 MANAGER: Starting smart hotkey manager...");
        
        // Clone Arc references for closure
        let current_keys = self.current_keys.clone();
        let key_press_times = self.key_press_times.clone();
        let key_press_count = self.key_press_count.clone();
        let has_started_session = self.has_started_session.clone();
        let session_start_time = self.session_start_time.clone();
        let last_key_press_time = self.last_key_press_time.clone();
        let last_key_release_time = self.last_key_release_time.clone();
        let double_press_timeout = self.double_press_timeout;
        let registered_shortcuts = self.registered_shortcuts.clone();
        let is_paused = self.is_paused.clone();
        let on_hotkey_pressed = self.on_hotkey_pressed.clone();
        let total_key_events = self.total_key_events.clone();
        let total_matches = self.total_matches.clone();
        
        // Start hook với callback
        self.hook.start_hook(move |vk_code, is_key_down| {
            // Increment event counter
            if let Ok(mut counter) = total_key_events.lock() {
                *counter += 1;
            }
            
            // Handle key event
            Self::handle_key_event_static(
                vk_code,
                is_key_down,
                &current_keys,
                &key_press_times,
                &key_press_count,
                &has_started_session,
                &session_start_time,
                &last_key_press_time,
                &last_key_release_time,
                double_press_timeout,
                &registered_shortcuts,
                &is_paused,
                &on_hotkey_pressed,
                &total_matches,
            );
        })?;
        
        log::info!("✅ MANAGER: Smart hotkey manager started successfully");
        Ok(())
    }
    
    /// Stop manager - Unhook và cleanup
    pub fn stop(&mut self) -> Result<(), String> {
        log::info!("🛑 MANAGER: Stopping manager...");
        
        self.hook.stop_hook()?;
        
        // Clear session state
        if let Ok(mut keys) = self.current_keys.lock() {
            keys.clear();
        }
        if let Ok(mut times) = self.key_press_times.lock() {
            times.clear();
        }
        if let Ok(mut count) = self.key_press_count.lock() {
            count.clear();
        }
        
        log::info!("✅ MANAGER: Manager stopped");
        Ok(())
    }
    
    /// Register hotkey (NO validation - accept anything)
    /// 
    /// Học từ 11old: Accept any shortcut text, normalize later
    /// Examples: "Ctrl+T", "F5", "Double Space", "Phím 173"
    pub fn register(&self, name: &str, shortcut: &str) -> Result<(), String> {
        log::info!("📝 MANAGER: Registering '{}' = '{}'", name, shortcut);
        
        // Create normalized pattern (Phase 4 ✅)
        let pattern = pattern::create_pattern(shortcut);
        
        let info = ShortcutInfo::new(name, shortcut, &pattern);
        
        if let Ok(mut shortcuts) = self.registered_shortcuts.lock() {
            shortcuts.insert(name.to_string(), info);
            log::info!("✅ MANAGER: '{}' registered (pattern: {})", name, pattern);
            Ok(())
        } else {
            Err("Failed to acquire shortcuts lock".to_string())
        }
    }
    
    /// Unregister hotkey
    pub fn unregister(&self, name: &str) -> Result<(), String> {
        if let Ok(mut shortcuts) = self.registered_shortcuts.lock() {
            if shortcuts.remove(name).is_some() {
                log::info!("🗑️  MANAGER: Unregistered '{}'", name);
                Ok(())
            } else {
                log::warn!("⚠️  MANAGER: '{}' not found for unregistration", name);
                Err(format!("Shortcut '{}' not found", name))
            }
        } else {
            Err("Failed to acquire shortcuts lock".to_string())
        }
    }
    
    /// Set callback function được gọi khi hotkey matched
    pub fn set_callback<F>(&self, callback: F)
    where
        F: Fn(String) + Send + Sync + 'static,
    {
        if let Ok(mut cb) = self.on_hotkey_pressed.lock() {
            *cb = Some(Box::new(callback));
            log::info!("📞 MANAGER: Callback registered");
        }
    }
    
    /// Pause shortcut matching (học từ 11old)
    pub fn pause(&self) {
        if let Ok(mut paused) = self.is_paused.lock() {
            *paused = true;
            
            // Clear session state
            if let Ok(mut keys) = self.current_keys.lock() {
                keys.clear();
            }
            if let Ok(mut times) = self.key_press_times.lock() {
                times.clear();
            }
            if let Ok(mut count) = self.key_press_count.lock() {
                count.clear();
            }
            if let Ok(mut started) = self.has_started_session.lock() {
                *started = false;
            }
            
            log::info!("🔒 MANAGER: Paused (session cleared)");
        }
    }
    
    /// Resume shortcut matching (học từ 11old)
    pub fn resume(&self) {
        if let Ok(mut paused) = self.is_paused.lock() {
            *paused = false;
            log::info!("🔓 MANAGER: Resumed");
        }
    }
    
    /// Check if manager is paused
    pub fn is_paused(&self) -> bool {
        self.is_paused.lock().map(|p| *p).unwrap_or(false)
    }
    
    /// Get statistics
    pub fn get_stats(&self) -> ManagerStats {
        let total_events = self.total_key_events.lock().map(|c| *c).unwrap_or(0);
        let total_matches = self.total_matches.lock().map(|m| *m).unwrap_or(0);
        let registered = self.registered_shortcuts.lock().map(|s| s.len()).unwrap_or(0);
        
        ManagerStats {
            total_key_events: total_events,
            total_matches,
            registered_shortcuts: registered,
        }
    }
    
    // ══════════════════════════════════════════════════════════════════
    // STATIC METHODS (được gọi từ hook callback)
    // ══════════════════════════════════════════════════════════════════
    
    /// Handle key event - Static method vì được gọi từ hook callback
    /// 
    /// Học từ 11old: HandleKeyWithSmartLogic
    #[allow(clippy::too_many_arguments)]
    fn handle_key_event_static(
        vk_code: i32,
        is_key_down: bool,
        current_keys: &Arc<Mutex<HashSet<i32>>>,
        key_press_times: &Arc<Mutex<HashMap<i32, Instant>>>,
        key_press_count: &Arc<Mutex<HashMap<i32, u32>>>,
        has_started_session: &Arc<Mutex<bool>>,
        session_start_time: &Arc<Mutex<Instant>>,
        last_key_press_time: &Arc<Mutex<HashMap<i32, Instant>>>,
        last_key_release_time: &Arc<Mutex<HashMap<i32, Instant>>>,
        double_press_timeout: Duration,
        registered_shortcuts: &Arc<Mutex<HashMap<String, ShortcutInfo>>>,
        is_paused: &Arc<Mutex<bool>>,
        on_hotkey_pressed: &Arc<Mutex<Option<Box<dyn Fn(String) + Send + Sync>>>>,
        total_matches: &Arc<Mutex<u64>>,
    ) {
        // Check if paused
        if let Ok(paused) = is_paused.lock() {
            if *paused {
                return; // Skip when paused
            }
        }
        
        if is_key_down {
            Self::handle_key_down(
                vk_code,
                current_keys,
                key_press_times,
                key_press_count,
                has_started_session,
                session_start_time,
                last_key_press_time,
                last_key_release_time,
                double_press_timeout,
                registered_shortcuts,
                on_hotkey_pressed,
                total_matches,
            );
        } else {
            Self::handle_key_up(
                vk_code,
                current_keys,
                key_press_times,
                key_press_count,
                has_started_session,
                session_start_time,
                last_key_release_time,
            );
        }
    }
    
    /// Handle key down event (học từ 11old)
    #[allow(clippy::too_many_arguments)]
    fn handle_key_down(
        vk_code: i32,
        current_keys: &Arc<Mutex<HashSet<i32>>>,
        key_press_times: &Arc<Mutex<HashMap<i32, Instant>>>,
        key_press_count: &Arc<Mutex<HashMap<i32, u32>>>,
        has_started_session: &Arc<Mutex<bool>>,
        session_start_time: &Arc<Mutex<Instant>>,
        last_key_press_time: &Arc<Mutex<HashMap<i32, Instant>>>,
        last_key_release_time: &Arc<Mutex<HashMap<i32, Instant>>>,
        double_press_timeout: Duration,
        registered_shortcuts: &Arc<Mutex<HashMap<String, ShortcutInfo>>>,
        on_hotkey_pressed: &Arc<Mutex<Option<Box<dyn Fn(String) + Send + Sync>>>>,
        total_matches: &Arc<Mutex<u64>>,
    ) {
        let now = Instant::now();
        
        // Check double-press FIRST (học từ 11old)
        let is_double_press = Self::check_double_press(
            vk_code,
            now,
            last_key_press_time,
            last_key_release_time,
            double_press_timeout,
        );
        
        if is_double_press {
            // Fire double-press pattern (Phase 4 ✅)
            let key_name = pattern::vk_to_key_name(vk_code);
            let double_pattern = format!("double {}", key_name.to_lowercase());
            log::info!("🔥 DOUBLE PRESS: {} detected (pattern: {})", key_name, double_pattern);
            
            Self::check_matches(
                &double_pattern,
                registered_shortcuts,
                on_hotkey_pressed,
                total_matches,
            );
            return; // Don't continue with normal flow
        }
        
        // Start session if needed
        if let Ok(mut started) = has_started_session.lock() {
            if !*started {
                Self::start_session(
                    current_keys,
                    key_press_times,
                    key_press_count,
                    has_started_session,
                    session_start_time,
                );
            }
        }
        
        // Track key press
        if let Ok(mut keys) = current_keys.lock() {
            keys.insert(vk_code);
        }
        if let Ok(mut times) = key_press_times.lock() {
            times.insert(vk_code, now);
        }
        if let Ok(mut count) = key_press_count.lock() {
            *count.entry(vk_code).or_insert(0) += 1;
        }
        
        // Analyze current pattern
        let pattern = Self::analyze_current_pattern(current_keys);
        
        if !pattern.is_empty() {
            Self::check_matches(
                &pattern,
                registered_shortcuts,
                on_hotkey_pressed,
                total_matches,
            );
        }
    }
    
    /// Handle key up event (học từ 11old)
    fn handle_key_up(
        vk_code: i32,
        current_keys: &Arc<Mutex<HashSet<i32>>>,
        key_press_times: &Arc<Mutex<HashMap<i32, Instant>>>,
        key_press_count: &Arc<Mutex<HashMap<i32, u32>>>,
        has_started_session: &Arc<Mutex<bool>>,
        session_start_time: &Arc<Mutex<Instant>>,
        last_key_release_time: &Arc<Mutex<HashMap<i32, Instant>>>,
    ) {
        // Track release time for double-press detection
        if let Ok(mut release_times) = last_key_release_time.lock() {
            release_times.insert(vk_code, Instant::now());
        }
        
        // Remove from current keys
        if let Ok(mut keys) = current_keys.lock() {
            keys.remove(&vk_code);
        }
        if let Ok(mut times) = key_press_times.lock() {
            times.remove(&vk_code);
        }
        
        // Complete session if no keys pressed
        if let Ok(keys) = current_keys.lock() {
            if keys.is_empty() {
                Self::complete_session(
                    current_keys,
                    key_press_times,
                    key_press_count,
                    has_started_session,
                    session_start_time,
                );
            }
        }
    }
    
    /// Check double-press detection (học từ 11old: CheckSmartDoublePress)
    fn check_double_press(
        vk_code: i32,
        now: Instant,
        last_key_press_time: &Arc<Mutex<HashMap<i32, Instant>>>,
        last_key_release_time: &Arc<Mutex<HashMap<i32, Instant>>>,
        timeout: Duration,
    ) -> bool {
        let mut is_double = false;
        
        if let Ok(mut press_times) = last_key_press_time.lock() {
            if let Some(&last_press) = press_times.get(&vk_code) {
                let time_diff = now - last_press;
                
                if time_diff <= timeout {
                    // Check if there was a release between presses
                    if let Ok(release_times) = last_key_release_time.lock() {
                        if let Some(&last_release) = release_times.get(&vk_code) {
                            if last_release > last_press {
                                // Valid double press!
                                is_double = true;
                                
                                // Reset for next double press
                                press_times.remove(&vk_code);
                            }
                        }
                    }
                }
            }
            
            if !is_double {
                // Update last press time
                press_times.insert(vk_code, now);
            }
        }
        
        is_double
    }
    
    /// Start session (học từ 11old: StartSmartSession)
    fn start_session(
        current_keys: &Arc<Mutex<HashSet<i32>>>,
        key_press_times: &Arc<Mutex<HashMap<i32, Instant>>>,
        key_press_count: &Arc<Mutex<HashMap<i32, u32>>>,
        has_started_session: &Arc<Mutex<bool>>,
        session_start_time: &Arc<Mutex<Instant>>,
    ) {
        if let Ok(mut keys) = current_keys.lock() {
            keys.clear();
        }
        if let Ok(mut times) = key_press_times.lock() {
            times.clear();
        }
        if let Ok(mut count) = key_press_count.lock() {
            count.clear();
        }
        if let Ok(mut started) = has_started_session.lock() {
            *started = true;
        }
        if let Ok(mut start_time) = session_start_time.lock() {
            *start_time = Instant::now();
        }
        
        log::debug!("🧠 SESSION: Started");
    }
    
    /// Complete session (học từ 11old: CompleteSmartSession)
    fn complete_session(
        current_keys: &Arc<Mutex<HashSet<i32>>>,
        key_press_times: &Arc<Mutex<HashMap<i32, Instant>>>,
        key_press_count: &Arc<Mutex<HashMap<i32, u32>>>,
        has_started_session: &Arc<Mutex<bool>>,
        session_start_time: &Arc<Mutex<Instant>>,
    ) {
        let duration = if let Ok(start_time) = session_start_time.lock() {
            Instant::now() - *start_time
        } else {
            Duration::from_secs(0)
        };
        
        if let Ok(mut started) = has_started_session.lock() {
            *started = false;
        }
        
        log::debug!("🧠 SESSION: Completed ({:?})", duration);
    }
    
    /// Analyze current pattern (học từ 11old: AnalyzeCurrentPattern)
    /// Returns pattern string like "ctrl+t" or "f5"
    fn analyze_current_pattern(current_keys: &Arc<Mutex<HashSet<i32>>>) -> String {
        if let Ok(keys) = current_keys.lock() {
            if keys.is_empty() {
                return String::new();
            }
            
            // Use pattern::create_pattern_from_keys (Phase 4 ✅)
            pattern::create_pattern_from_keys(&keys)
        } else {
            String::new()
        }
    }
    
    /// Check matches against registered shortcuts (học từ 11old: CheckSmartMatches)
    fn check_matches(
        current_pattern: &str,
        registered_shortcuts: &Arc<Mutex<HashMap<String, ShortcutInfo>>>,
        on_hotkey_pressed: &Arc<Mutex<Option<Box<dyn Fn(String) + Send + Sync>>>>,
        total_matches: &Arc<Mutex<u64>>,
    ) {
        if let Ok(shortcuts) = registered_shortcuts.lock() {
            for (name, info) in shortcuts.iter() {
                if !info.is_enabled {
                    log::debug!("⏭️  MATCH: Skipping disabled shortcut '{}'", name);
                    continue;
                }
                
                // Performance monitoring
                let match_start = std::time::Instant::now();
                
                // Use pattern::is_match for smart matching (Phase 4 ✅)
                if pattern::is_match(current_pattern, &info.pattern) {
                    let match_duration = match_start.elapsed();
                    
                    log::info!(
                        "🔥 MATCH: '{}' = '{}' triggered! (current: '{}' matched registered: '{}', duration: {:?})", 
                        name, info.shortcut_text, current_pattern, info.pattern, match_duration
                    );
                    
                    // Performance warning if slow
                    if match_duration.as_millis() > 1 {
                        log::warn!("⚠️  MATCH: Slow pattern match detected ({:?})", match_duration);
                    }
                    
                    // Increment counter
                    if let Ok(mut counter) = total_matches.lock() {
                        *counter += 1;
                    }
                    
                    // Fire callback with error handling
                    if let Ok(callback) = on_hotkey_pressed.lock() {
                        if let Some(ref cb) = *callback {
                            // Catch panics to prevent crash
                            let result = std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| {
                                cb(name.clone());
                            }));
                            
                            if let Err(e) = result {
                                log::error!("❌ MATCH: Callback panicked for '{}': {:?}", name, e);
                            }
                        } else {
                            log::warn!("⚠️  MATCH: No callback registered for '{}'", name);
                        }
                    } else {
                        log::error!("❌ MATCH: Failed to acquire callback lock for '{}'", name);
                    }
                    
                    break; // Stop after first match
                }
            }
        } else {
            log::error!("❌ MATCH: Failed to acquire shortcuts lock");
        }
    }
}

impl Default for SmartHotkeyManager {
    fn default() -> Self {
        Self::new()
    }
}

// SAFETY: SmartHotkeyManager is Send despite containing HHOOK because:
// 1. Hook operations are synchronized with Arc<Mutex<>>
// 2. Hook handle is only accessed from proper Windows threads
// 3. All state is protected by Mutex
unsafe impl Send for SmartHotkeyManager {}
unsafe impl Sync for SmartHotkeyManager {}

impl Drop for SmartHotkeyManager {
    fn drop(&mut self) {
        log::info!("🧠 MANAGER: Dropping manager, stopping hook...");
        let _ = self.stop();
        
        // Log final statistics
        let stats = self.get_stats();
        log::info!(
            "📊 MANAGER: Final stats - Events: {}, Matches: {}, Shortcuts: {}",
            stats.total_key_events,
            stats.total_matches,
            stats.registered_shortcuts
        );
    }
}

// ══════════════════════════════════════════════════════════════════
// STATISTICS
// ══════════════════════════════════════════════════════════════════

/// Manager statistics
#[derive(Debug, Clone, serde::Serialize)]
pub struct ManagerStats {
    pub total_key_events: u64,
    pub total_matches: u64,
    pub registered_shortcuts: usize,
}

// ══════════════════════════════════════════════════════════════════
// TESTS
// ══════════════════════════════════════════════════════════════════

#[cfg(test)]
mod tests {
    use super::*;
    
    #[test]
    fn test_manager_creation() {
        let manager = SmartHotkeyManager::new();
        assert!(!manager.is_paused());
    }
    
    #[test]
    fn test_manager_default() {
        let manager = SmartHotkeyManager::default();
        assert!(!manager.is_paused());
    }
    
    #[test]
    fn test_register_shortcut() {
        let manager = SmartHotkeyManager::new();
        assert!(manager.register("test", "Ctrl+T").is_ok());
        
        let stats = manager.get_stats();
        assert_eq!(stats.registered_shortcuts, 1);
    }
    
    #[test]
    fn test_unregister_shortcut() {
        let manager = SmartHotkeyManager::new();
        manager.register("test", "Ctrl+T").unwrap();
        
        assert!(manager.unregister("test").is_ok());
        
        let stats = manager.get_stats();
        assert_eq!(stats.registered_shortcuts, 0);
    }
    
    #[test]
    fn test_pause_resume() {
        let manager = SmartHotkeyManager::new();
        
        assert!(!manager.is_paused());
        
        manager.pause();
        assert!(manager.is_paused());
        
        manager.resume();
        assert!(!manager.is_paused());
    }
    
    #[test]
    fn test_callback_registration() {
        let manager = SmartHotkeyManager::new();
        let called = Arc::new(Mutex::new(false));
        let called_clone = called.clone();
        
        manager.set_callback(move |_name| {
            *called_clone.lock().unwrap() = true;
        });
        
        // Callback is registered
        if let Ok(cb) = manager.on_hotkey_pressed.lock() {
            assert!(cb.is_some());
        }
    }
    
    #[test]
    fn test_statistics() {
        let manager = SmartHotkeyManager::new();
        
        let stats = manager.get_stats();
        assert_eq!(stats.total_key_events, 0);
        assert_eq!(stats.total_matches, 0);
        assert_eq!(stats.registered_shortcuts, 0);
    }
}

// ══════════════════════════════════════════════════════════════════
// NOTES (học từ 11old)
// ══════════════════════════════════════════════════════════════════
//
// 1. Session Management:
//    - Track current pressed keys trong session
//    - Start session on first key down
//    - Complete session khi all keys released
//
// 2. Double-Press Detection:
//    - Check BEFORE normal flow
//    - Require: Press → Release → Press trong 500ms
//    - Fire "Double X" pattern immediately
//
// 3. Pattern Analysis:
//    - Convert current keys → pattern string
//    - Phase 4 sẽ implement smart normalization
//    - Cache patterns cho performance
//
// 4. Matching Logic:
//    - Check pattern against registered shortcuts
//    - Fire callback on first match
//    - Increment statistics
//
// 5. Pause/Resume:
//    - Pause khi capture hotkey (tránh trigger)
//    - Clear session state khi pause
//    - Resume khi capture xong
//
// 6. Thread Safety:
//    - ALL state wrapped trong Arc<Mutex<>>
//    - Hook callback chạy trên thread khác
//    - Lock phải release nhanh
//
// 7. Performance:
//    - <1ms per keystroke processing
//    - Simple pattern matching (Phase 4 sẽ optimize)
//    - Statistics tracking for monitoring
//
// ══════════════════════════════════════════════════════════════════
