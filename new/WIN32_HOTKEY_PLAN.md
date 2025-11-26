# 🎯 KẾ HOẠCH TRIỂN KHAI WIN32 API CHO PHÍM TẮT

**Mục tiêu:** Implement Win32 API hotkey system học từ 11old để support:
- ✅ Single key (F5, Space, A)
- ✅ Modifier-only (Ctrl, Shift, Alt)
- ✅ Duplicate keys (Ctrl+Ctrl, Double Space)
- ✅ Special keys (Media keys: Phím 173, 174, 175...)
- ✅ All combinations từ 11old

---

## 📊 SO SÁNH 2 APPROACHES

| Feature | `tauri-plugin-global-shortcut` (Hiện tại) | Win32 API (Mục tiêu) |
|---------|-------------------------------------------|----------------------|
| **Platform** | Cross-platform (Win/Mac/Linux) | Windows-only |
| **Single key** | ❌ Không | ✅ Có |
| **Modifier-only** | ❌ Không | ✅ Có |
| **Duplicate keys** | ❌ Không | ✅ Có (Double Space) |
| **Special keys** | ⚠️ Limited | ✅ Full (Phím 173-255) |
| **Complexity** | 🟢 Low (50 lines) | 🔴 High (800+ lines) |
| **Maintenance** | 🟢 Easy (plugin maintained) | 🔴 Hard (custom code) |
| **Error handling** | 🟢 Plugin handles | 🔴 Manual handle |

---

## 🏗️ ARCHITECTURE - HỌC TỪ 11OLD

### **1. Core Components (3 modules)**

```
src-tauri/src/services/
├── hotkey/                          # NEW MODULE
│   ├── mod.rs                       # Module exports
│   ├── hook.rs                      # Low-level keyboard hook (WH_KEYBOARD_LL)
│   ├── manager.rs                   # Smart pattern manager (học từ SmartPureHotkeyService)
│   ├── pattern.rs                   # Pattern matching & normalization
│   └── types.rs                     # Shared types & constants
├── hotkey.rs                        # EXISTING - Keep as fallback
└── clipboard.rs                     # EXISTING - Already done
```

### **2. Key Classes (Học từ 11old)**

#### **A. LowLevelKeyboardHook (hook.rs)**
```rust
// Tương đương: 11old\Infrastructure\LowLevelKeyboardHook.cs
pub struct LowLevelKeyboardHook {
    hook_handle: Option<HHOOK>,
    callback: Box<dyn Fn(i32, bool) -> bool>, // vkCode, isKeyDown -> handled?
}

impl LowLevelKeyboardHook {
    // SetWindowsHookEx(WH_KEYBOARD_LL, ...)
    pub fn start_hook(&mut self) -> Result<(), String>;
    
    // UnhookWindowsHookEx
    pub fn stop_hook(&mut self) -> Result<(), String>;
    
    // Hook callback - Called by Windows for EVERY keystroke
    unsafe extern "system" fn hook_proc(
        code: i32, 
        wparam: WPARAM, 
        lparam: LPARAM
    ) -> LRESULT;
}
```

**Học từ 11old:**
- Hook callback phải là `extern "system"` (Windows calling convention)
- Dùng `CallNextHookEx` để chain hooks
- Thread-safe với `Arc<Mutex<>>` cho callback
- Cleanup trong Drop trait

#### **B. SmartHotkeyManager (manager.rs)**
```rust
// Tương đương: 11old\Services\Hotkeys\SmartPureHotkeyService.cs
pub struct SmartHotkeyManager {
    // Low-level hook
    keyboard_hook: LowLevelKeyboardHook,
    
    // Session management (học từ 11old)
    current_keys: HashSet<i32>,              // Keys hiện đang nhấn
    key_press_times: HashMap<i32, Instant>,  // Thời gian nhấn
    key_press_count: HashMap<i32, u32>,      // Đếm số lần nhấn
    
    // Double-press detection
    last_key_press_time: HashMap<i32, Instant>,
    last_key_release_time: HashMap<i32, Instant>,
    double_press_timeout: Duration,          // 500ms
    
    // Registered shortcuts
    registered_shortcuts: HashMap<String, ShortcutInfo>,
    
    // Pause/Resume (học từ 11old)
    is_paused: bool,
    
    // Event callback
    on_hotkey_pressed: Option<Box<dyn Fn(String) + Send + Sync>>,
}

impl SmartHotkeyManager {
    // Register shortcut - NO validation, accept anything
    pub fn register(&mut self, name: &str, shortcut: &str) -> Result<(), String>;
    
    // Handle key event from hook
    fn handle_key_event(&mut self, vk_code: i32, is_key_down: bool);
    
    // Session management (học từ 11old)
    fn start_session(&mut self);
    fn complete_session(&mut self);
    
    // Pattern analysis (học từ 11old)
    fn analyze_current_pattern(&self) -> String;
    fn check_matches(&self, pattern: &str);
    
    // Double-press detection (học từ 11old)
    fn check_double_press(&mut self, vk_code: i32) -> bool;
    
    // Pause/Resume (học từ 11old)
    pub fn pause(&mut self);
    pub fn resume(&mut self);
}
```

**Học từ 11old:**
- Session-based detection (track keys trong session)
- Double-press với proper timing (500ms timeout)
- Smart pattern matching (Ctrl+T vs T+Ctrl đều match)
- Pause/Resume để tránh trigger khi đang capture hotkey
- Usage statistics để optimize performance

#### **C. Pattern Matching (pattern.rs)**
```rust
// Học từ 11old: CreateSmartPattern, CreateIntelligentPattern
pub fn create_pattern(shortcut: &str) -> Pattern {
    // Parse "Ctrl+T", "Double Space", "Phím 173"
    // Return normalized pattern for matching
}

pub fn normalize_pattern(pattern: &str) -> String {
    // Normalize: "Ctrl+T" == "T+Ctrl" == "ctrl+t"
}

pub fn is_match(current: &str, registered: &str) -> bool {
    // Smart matching với aliases
}

pub fn vk_to_key_name(vk_code: i32) -> String {
    // VK_CONTROL → "Ctrl"
    // VK_F5 → "F5"
    // 173 → "Phím 173"
}
```

---

## 📝 IMPLEMENTATION PLAN

### **Phase 1: Foundation (2-3 giờ)**

#### **Step 1.1: Create module structure**
```bash
# Create new module
mkdir src-tauri/src/services/hotkey
touch src-tauri/src/services/hotkey/mod.rs
touch src-tauri/src/services/hotkey/hook.rs
touch src-tauri/src/services/hotkey/manager.rs
touch src-tauri/src/services/hotkey/pattern.rs
touch src-tauri/src/services/hotkey/types.rs
```

#### **Step 1.2: Add Windows dependencies (already done)**
```toml
# Cargo.toml - ALREADY ADDED ✅
[target.'cfg(windows)'.dependencies]
windows = { version = "0.58", features = [
    "Win32_Foundation",
    "Win32_UI_Input_KeyboardAndMouse",
    "Win32_UI_WindowsAndMessaging",
] }
```

#### **Step 1.3: Define types (types.rs)**
```rust
use std::time::Instant;

#[derive(Debug, Clone)]
pub struct ShortcutInfo {
    pub name: String,
    pub shortcut_text: String,
    pub pattern: String,
    pub registered_at: Instant,
    pub is_enabled: bool,
}

#[derive(Debug)]
pub struct KeyEvent {
    pub vk_code: i32,
    pub is_key_down: bool,
    pub timestamp: Instant,
}

pub const WH_KEYBOARD_LL: i32 = 13;
pub const WM_KEYDOWN: u32 = 0x0100;
pub const WM_KEYUP: u32 = 0x0101;
pub const WM_SYSKEYDOWN: u32 = 0x0104;
pub const WM_SYSKEYUP: u32 = 0x0105;
```

---

### **Phase 2: Low-Level Hook (3-4 giờ)**

#### **Step 2.1: Implement hook.rs**
```rust
use windows::Win32::UI::WindowsAndMessaging::{
    SetWindowsHookExW, UnhookWindowsHookEx, CallNextHookEx,
    HHOOK, KBDLLHOOKSTRUCT, WH_KEYBOARD_LL,
};
use windows::Win32::Foundation::{WPARAM, LPARAM, LRESULT};
use std::sync::{Arc, Mutex};

// Global state for hook callback (học từ 11old)
static mut HOOK_CALLBACK: Option<Arc<Mutex<Box<dyn Fn(i32, bool) + Send>>>> = None;

pub struct LowLevelKeyboardHook {
    hook_handle: Option<HHOOK>,
}

impl LowLevelKeyboardHook {
    pub fn new() -> Self {
        Self { hook_handle: None }
    }
    
    pub fn start_hook<F>(&mut self, callback: F) -> Result<(), String>
    where
        F: Fn(i32, bool) + Send + 'static,
    {
        log::info!("🔗 HOOK: Starting low-level keyboard hook...");
        
        unsafe {
            // Store callback in global state
            HOOK_CALLBACK = Some(Arc::new(Mutex::new(Box::new(callback))));
            
            // Install hook
            let hook = SetWindowsHookExW(
                WH_KEYBOARD_LL,
                Some(hook_proc),
                None, // hMod - None for current process
                0,    // dwThreadId - 0 for all threads
            ).map_err(|e| format!("Failed to install hook: {:?}", e))?;
            
            self.hook_handle = Some(hook);
            log::info!("✅ HOOK: Low-level keyboard hook installed");
            Ok(())
        }
    }
    
    pub fn stop_hook(&mut self) -> Result<(), String> {
        if let Some(hook) = self.hook_handle.take() {
            unsafe {
                UnhookWindowsHookEx(hook)
                    .map_err(|e| format!("Failed to unhook: {:?}", e))?;
                HOOK_CALLBACK = None;
                log::info!("🔗 HOOK: Hook removed");
            }
        }
        Ok(())
    }
}

// Hook callback - Called by Windows for every keystroke
unsafe extern "system" fn hook_proc(
    ncode: i32,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    if ncode >= 0 {
        let kbd = *(lparam.0 as *const KBDLLHOOKSTRUCT);
        let vk_code = kbd.vkCode as i32;
        let is_key_down = wparam.0 == WM_KEYDOWN as usize || 
                         wparam.0 == WM_SYSKEYDOWN as usize;
        
        // Call Rust callback
        if let Some(callback) = &HOOK_CALLBACK {
            if let Ok(cb) = callback.lock() {
                cb(vk_code, is_key_down);
            }
        }
    }
    
    CallNextHookEx(None, ncode, wparam, lparam)
}

impl Drop for LowLevelKeyboardHook {
    fn drop(&mut self) {
        let _ = self.stop_hook();
    }
}
```

**Học từ 11old:**
- Global static cho callback (Windows callback không thể capture variables)
- `extern "system"` calling convention
- `CallNextHookEx` để chain hooks properly
- Cleanup trong Drop

---

### **Phase 3: Smart Manager (4-5 giờ)**

#### **Step 3.1: Implement manager.rs (Core logic)**
```rust
use std::collections::{HashMap, HashSet};
use std::time::{Duration, Instant};
use super::hook::LowLevelKeyboardHook;
use super::types::ShortcutInfo;
use super::pattern;

pub struct SmartHotkeyManager {
    hook: LowLevelKeyboardHook,
    
    // Session state (học từ 11old)
    current_keys: HashSet<i32>,
    key_press_times: HashMap<i32, Instant>,
    key_press_count: HashMap<i32, u32>,
    has_started_session: bool,
    session_start_time: Instant,
    
    // Double-press detection (học từ 11old)
    last_key_press_time: HashMap<i32, Instant>,
    last_key_release_time: HashMap<i32, Instant>,
    double_press_timeout: Duration,
    
    // Registered shortcuts
    registered_shortcuts: HashMap<String, ShortcutInfo>,
    
    // Pause/Resume
    is_paused: bool,
    
    // Event callback
    on_hotkey_pressed: Option<Box<dyn Fn(String) + Send + Sync>>,
}

impl SmartHotkeyManager {
    pub fn new() -> Self {
        Self {
            hook: LowLevelKeyboardHook::new(),
            current_keys: HashSet::new(),
            key_press_times: HashMap::new(),
            key_press_count: HashMap::new(),
            has_started_session: false,
            session_start_time: Instant::now(),
            last_key_press_time: HashMap::new(),
            last_key_release_time: HashMap::new(),
            double_press_timeout: Duration::from_millis(500),
            registered_shortcuts: HashMap::new(),
            is_paused: false,
            on_hotkey_pressed: None,
        }
    }
    
    pub fn start(&mut self) -> Result<(), String> {
        log::info!("🚀 MANAGER: Starting smart hotkey manager...");
        
        // Start low-level hook
        self.hook.start_hook(move |vk_code, is_key_down| {
            // This callback is called from Windows hook thread
            // Need to send to manager somehow...
            // Solution: Use channel or Arc<Mutex<Manager>>
            log::debug!("KEY EVENT: VK_{} {}", vk_code, if is_key_down { "DOWN" } else { "UP" });
        })?;
        
        Ok(())
    }
    
    pub fn register(&mut self, name: &str, shortcut: &str) -> Result<(), String> {
        log::info!("📝 MANAGER: Registering '{}' = '{}'", name, shortcut);
        
        let pattern = pattern::create_pattern(shortcut);
        
        let info = ShortcutInfo {
            name: name.to_string(),
            shortcut_text: shortcut.to_string(),
            pattern,
            registered_at: Instant::now(),
            is_enabled: true,
        };
        
        self.registered_shortcuts.insert(name.to_string(), info);
        Ok(())
    }
    
    // Handle key event (học từ 11old: HandleKeyWithSmartLogic)
    fn handle_key_event(&mut self, vk_code: i32, is_key_down: bool) {
        if self.is_paused {
            return; // Skip when paused
        }
        
        if is_key_down {
            // Check double-press FIRST
            if self.check_double_press(vk_code) {
                let key_name = pattern::vk_to_key_name(vk_code);
                let double_pattern = format!("Double {}", key_name);
                self.check_matches(&double_pattern);
                return; // Don't continue with normal flow
            }
            
            // Start session if needed
            if !self.has_started_session {
                self.start_session();
            }
            
            // Track key press
            self.current_keys.insert(vk_code);
            self.key_press_times.insert(vk_code, Instant::now());
            *self.key_press_count.entry(vk_code).or_insert(0) += 1;
            
            // Analyze pattern
            let pattern = self.analyze_current_pattern();
            if !pattern.is_empty() {
                self.check_matches(&pattern);
            }
        } else {
            // Key release
            self.last_key_release_time.insert(vk_code, Instant::now());
            self.current_keys.remove(&vk_code);
            self.key_press_times.remove(&vk_code);
            
            if self.current_keys.is_empty() {
                self.complete_session();
            }
        }
    }
    
    // Double-press detection (học từ 11old: CheckSmartDoublePress)
    fn check_double_press(&mut self, vk_code: i32) -> bool {
        let now = Instant::now();
        
        if let Some(&last_press) = self.last_key_press_time.get(&vk_code) {
            let time_diff = now - last_press;
            
            if time_diff <= self.double_press_timeout {
                // Check if there was a release between presses
                if let Some(&last_release) = self.last_key_release_time.get(&vk_code) {
                    if last_release > last_press {
                        log::info!("🔥 DOUBLE PRESS: VK_{} detected ({:?})", vk_code, time_diff);
                        
                        // Reset for next double press
                        self.last_key_press_time.remove(&vk_code);
                        self.last_key_release_time.remove(&vk_code);
                        
                        return true;
                    }
                }
            }
        }
        
        // Update last press time
        self.last_key_press_time.insert(vk_code, now);
        false
    }
    
    // Session management (học từ 11old)
    fn start_session(&mut self) {
        self.current_keys.clear();
        self.key_press_times.clear();
        self.key_press_count.clear();
        self.has_started_session = true;
        self.session_start_time = Instant::now();
        log::debug!("🧠 SESSION: Started");
    }
    
    fn complete_session(&mut self) {
        let duration = Instant::now() - self.session_start_time;
        self.has_started_session = false;
        log::debug!("🧠 SESSION: Completed ({:?})", duration);
    }
    
    // Analyze current pattern (học từ 11old: AnalyzeCurrentPattern)
    fn analyze_current_pattern(&self) -> String {
        if self.current_keys.is_empty() {
            return String::new();
        }
        
        pattern::create_pattern_from_keys(&self.current_keys)
    }
    
    // Check matches (học từ 11old: CheckSmartMatches)
    fn check_matches(&self, current_pattern: &str) {
        for (name, info) in &self.registered_shortcuts {
            if !info.is_enabled {
                continue;
            }
            
            if pattern::is_match(current_pattern, &info.pattern) {
                log::info!("🔥 MATCH: '{}' = '{}' triggered!", name, info.shortcut_text);
                
                if let Some(ref callback) = self.on_hotkey_pressed {
                    callback(name.clone());
                }
                break; // Stop after first match
            }
        }
    }
    
    // Pause/Resume (học từ 11old)
    pub fn pause(&mut self) {
        self.is_paused = true;
        self.current_keys.clear();
        self.has_started_session = false;
        log::info!("🔒 MANAGER: Paused");
    }
    
    pub fn resume(&mut self) {
        self.is_paused = false;
        log::info!("🔓 MANAGER: Resumed");
    }
}
```

---

### **Phase 4: Pattern Matching (2-3 giờ)**

#### **Step 4.1: Implement pattern.rs**
```rust
use std::collections::HashSet;

// Create pattern from shortcut text (học từ 11old: CreateSmartPattern)
pub fn create_pattern(shortcut: &str) -> String {
    let trimmed = shortcut.trim();
    
    // Handle double-press format
    if trimmed.to_lowercase().starts_with("double ") {
        return trimmed.to_string();
    }
    
    // Parse and normalize
    let parts: Vec<&str> = trimmed.split('+')
        .map(|p| p.trim())
        .filter(|p| !p.is_empty())
        .collect();
    
    if parts.is_empty() {
        return String::new();
    }
    
    if parts.len() == 1 {
        return parts[0].to_string();
    }
    
    // Sort by priority (modifiers first)
    let mut sorted = parts.to_vec();
    sorted.sort_by_key(|k| get_key_priority(k));
    
    sorted.join("+")
}

// Create pattern from current keys (học từ 11old: CreateIntelligentPattern)
pub fn create_pattern_from_keys(keys: &HashSet<i32>) -> String {
    if keys.is_empty() {
        return String::new();
    }
    
    // Convert VK codes to key names
    let mut key_names: Vec<String> = keys.iter()
        .map(|&vk| vk_to_key_name(vk))
        .collect();
    
    // Sort by priority
    key_names.sort_by_key(|k| get_key_priority(k));
    
    key_names.join("+")
}

// Smart matching (học từ 11old: IsSmartMatch)
pub fn is_match(current: &str, registered: &str) -> bool {
    if current.is_empty() || registered.is_empty() {
        return false;
    }
    
    // Exact match
    if current.eq_ignore_ascii_case(registered) {
        return true;
    }
    
    // Normalized match
    let norm_current = normalize_pattern(current);
    let norm_registered = normalize_pattern(registered);
    
    norm_current.eq_ignore_ascii_case(&norm_registered)
}

// Normalize pattern (học từ 11old: NormalizePattern)
pub fn normalize_pattern(pattern: &str) -> String {
    pattern.to_lowercase()
        .replace("leftctrl", "ctrl")
        .replace("rightctrl", "ctrl")
        .replace("leftshift", "shift")
        .replace("rightshift", "shift")
        .replace("leftalt", "alt")
        .replace("rightalt", "alt")
        .replace("lwin", "win")
        .replace("rwin", "win")
}

// VK code to key name (học từ 11old: GetSmartKeyName)
pub fn vk_to_key_name(vk_code: i32) -> String {
    match vk_code {
        // Modifiers
        0xA2 | 0xA3 => "Ctrl".to_string(),
        0xA0 | 0xA1 => "Shift".to_string(),
        0xA4 | 0xA5 => "Alt".to_string(),
        0x5B | 0x5C => "Win".to_string(),
        
        // Function keys F1-F24
        0x70..=0x87 => format!("F{}", vk_code - 0x70 + 1),
        
        // Letters A-Z
        0x41..=0x5A => ((vk_code as u8) as char).to_string(),
        
        // Numbers 0-9
        0x30..=0x39 => ((vk_code as u8) as char).to_string(),
        
        // Special keys
        0x20 => "Space".to_string(),
        0x0D => "Enter".to_string(),
        0x1B => "Escape".to_string(),
        0x08 => "Backspace".to_string(),
        0x2E => "Delete".to_string(),
        
        // Media keys (học từ 11old)
        0xAD => "Phím 173".to_string(),  // VolumeMute
        0xAE => "Phím 174".to_string(),  // VolumeDown
        0xAF => "Phím 175".to_string(),  // VolumeUp
        0xB0 => "Phím 176".to_string(),  // NextTrack
        0xB1 => "Phím 177".to_string(),  // PrevTrack
        
        // Fallback: "Phím XXX" format (học từ 11old)
        _ => format!("Phím {}", vk_code),
    }
}

// Key priority for sorting (học từ 11old: GetKeyPriority)
fn get_key_priority(key: &str) -> i32 {
    match key.to_lowercase().as_str() {
        "ctrl" => 1,
        "shift" => 2,
        "alt" => 3,
        "win" => 4,
        k if k.starts_with('f') => 10,
        k if k.len() == 1 && k.chars().next().unwrap().is_alphabetic() => 20,
        k if k.len() == 1 && k.chars().next().unwrap().is_numeric() => 30,
        _ => 100,
    }
}
```

---

### **Phase 5: Integration (2-3 giờ)**

#### **Step 5.1: Update lib.rs**
```rust
mod commands;
mod services;

use services::hotkey::manager::SmartHotkeyManager; // NEW

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tauri::Builder::default()
        .plugin(tauri_plugin_global_shortcut::Builder::new().build()) // Keep as fallback
        .setup(|app| {
            #[cfg(target_os = "windows")]
            {
                // Initialize Win32 hotkey manager
                let mut manager = SmartHotkeyManager::new();
                manager.start()?;
                app.manage(manager);
            }
            
            Ok(())
        })
        .invoke_handler(tauri::generate_handler![
            // ... existing handlers ...
            hotkey::register_win32_hotkey,    // NEW
            hotkey::unregister_win32_hotkey,  // NEW
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
```

#### **Step 5.2: Add new commands**
```rust
// commands/hotkey.rs
use tauri::State;
use crate::services::hotkey::manager::SmartHotkeyManager;

#[tauri::command]
#[cfg(target_os = "windows")]
pub fn register_win32_hotkey(
    manager: State<SmartHotkeyManager>,
    name: String,
    shortcut: String,
) -> Result<(), String> {
    manager.register(&name, &shortcut)
}

#[tauri::command]
#[cfg(target_os = "windows")]
pub fn unregister_win32_hotkey(
    manager: State<SmartHotkeyManager>,
    name: String,
) -> Result<(), String> {
    manager.unregister(&name)
}
```

---

## 🧪 TESTING STRATEGY

### **Test Cases (Học từ 11old)**

```typescript
// Frontend test scenarios
const testCases = [
  // Single keys
  { input: "F5", expected: "trigger" },
  { input: "Space", expected: "trigger" },
  { input: "A", expected: "trigger" },
  
  // Modifier-only
  { input: "Ctrl", expected: "trigger" },
  { input: "Shift+Ctrl", expected: "trigger" },
  
  // Standard combinations
  { input: "Ctrl+T", expected: "trigger" },
  { input: "Ctrl+Shift+A", expected: "trigger" },
  
  // Double-press
  { input: "Double Space", press: ["Space", "Space"], timeout: 300, expected: "trigger" },
  { input: "Double F5", press: ["F5", "F5"], timeout: 400, expected: "trigger" },
  
  // Special keys
  { input: "Phím 173", vkCode: 0xAD, expected: "trigger" }, // VolumeMute
  { input: "Phím 174", vkCode: 0xAE, expected: "trigger" }, // VolumeDown
  
  // Pattern normalization
  { register: "Ctrl+T", press: "T+Ctrl", expected: "trigger" }, // Order doesn't matter
];
```

### **Manual Testing**
1. ✅ Build project: `npm run tauri build`
2. ✅ Test each case từ table trên
3. ✅ Check logs: `logs.bat` để xem pattern matching
4. ✅ Test edge cases: Very fast typing, key spam, etc.

---

## 🚀 MIGRATION STRATEGY

### **Hybrid Approach (RECOMMENDED)**

```rust
// Use Win32 API on Windows, fallback to plugin on other platforms
pub enum HotkeyBackend {
    #[cfg(target_os = "windows")]
    Win32(SmartHotkeyManager),
    
    #[cfg(not(target_os = "windows"))]
    Plugin(PluginHotkeyManager),
}

impl HotkeyBackend {
    pub fn register(&mut self, name: &str, shortcut: &str) -> Result<(), String> {
        match self {
            #[cfg(target_os = "windows")]
            Self::Win32(manager) => manager.register(name, shortcut),
            
            #[cfg(not(target_os = "windows"))]
            Self::Plugin(manager) => manager.register(name, shortcut),
        }
    }
}
```

**Benefits:**
- ✅ Windows: Full power (single key, modifier-only, double-press)
- ✅ macOS/Linux: Still works với plugin (limited features)
- ✅ Gradual migration (test Win32 trước, rollback dễ dàng)

---

## ⏱️ TIMELINE ESTIMATE

| Phase | Tasks | Time | Status |
|-------|-------|------|--------|
| **Phase 1** | Foundation, module structure, types | 2-3 giờ | ⏳ Not started |
| **Phase 2** | Low-level hook implementation | 3-4 giờ | ⏳ Not started |
| **Phase 3** | Smart manager core logic | 4-5 giờ | ⏳ Not started |
| **Phase 4** | Pattern matching & normalization | 2-3 giờ | ⏳ Not started |
| **Phase 5** | Integration & commands | 2-3 giờ | ⏳ Not started |
| **Testing** | Unit tests + Manual testing | 3-4 giờ | ⏳ Not started |
| **Bug fixes** | Edge cases, performance tuning | 2-3 giờ | ⏳ Not started |
| **TOTAL** | | **18-25 giờ** | ⏳ Not started |

**Recommendation:** Split thành 3-4 working sessions (6-8 giờ mỗi session).

---

## 📊 RISKS & MITIGATION

| Risk | Impact | Probability | Mitigation |
|------|--------|-------------|------------|
| **Hook callback crashes** | 🔴 High | Medium | Extensive error handling, catch panics |
| **Thread safety issues** | 🔴 High | Medium | Use `Arc<Mutex<>>`, test multi-threading |
| **Memory leaks** | 🟡 Medium | Low | Proper Drop impl, Valgrind testing |
| **Pattern matching bugs** | 🟡 Medium | High | Comprehensive test suite từ 11old |
| **Performance degradation** | 🟢 Low | Low | Optimize hot paths, caching |

---

## ✅ SUCCESS CRITERIA

- [ ] Single key works (F5, Space, A)
- [ ] Modifier-only works (Ctrl, Shift+Ctrl)
- [ ] Double-press works (Double Space, Double F5)
- [ ] Special keys works (Phím 173-255)
- [ ] Pattern normalization works (Ctrl+T == T+Ctrl)
- [ ] No crashes sau 1000+ keystrokes
- [ ] No memory leaks sau 8 giờ chạy
- [ ] Performance: <5ms pattern matching
- [ ] Pause/Resume works correctly
- [ ] Backwards compatible với plugin (fallback)

---

## 📚 REFERENCES

- **11old Code:**
  - `Services/Hotkeys/SmartPureHotkeyService.cs` - Core logic
  - `Infrastructure/LowLevelKeyboardHook.cs` - Hook implementation
  - `Infrastructure/GlobalKeyboardHook.cs` - Alternative hook
  
- **Windows API Docs:**
  - SetWindowsHookExW: https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowshookexw
  - KBDLLHOOKSTRUCT: https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-kbdllhookstruct
  - Virtual Key Codes: https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes

- **Rust windows-rs:**
  - Crate: https://crates.io/crates/windows
  - Examples: https://github.com/microsoft/windows-rs/tree/master/examples

---

**Next Steps:**
1. Review và approve plan này
2. Start Phase 1: Foundation setup
3. Commit sau mỗi phase
4. Test thoroughly trước khi merge

---

*Created: 2025-11-27*
*Author: AI Assistant + User*
*Based on: 11old codebase analysis*
