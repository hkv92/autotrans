/// Win32 Hotkey System - Low-Level Keyboard Hook
/// Học từ: 11old\Infrastructure\LowLevelKeyboardHook.cs
/// 
/// Sử dụng SetWindowsHookExW với WH_KEYBOARD_LL để capture TẤT CẢ keystrokes
/// trước khi chúng được xử lý bởi application
///
/// CRITICAL: Hook callback PHẢI là extern "system" fn và KHÔNG THỂ capture variables
/// → Dùng global static với Mutex để share state

use windows::Win32::Foundation::{HWND, LPARAM, LRESULT, WPARAM};
use windows::Win32::UI::WindowsAndMessaging::{
    CallNextHookEx, SetWindowsHookExW, UnhookWindowsHookEx, 
    KBDLLHOOKSTRUCT, HHOOK, WINDOWS_HOOK_ID,
    GetMessageW, TranslateMessage, DispatchMessageW, PostThreadMessageW,
    WM_QUIT, MSG,
};
use std::sync::{Arc, Mutex};
use std::thread;

use super::types::{WH_KEYBOARD_LL, WM_KEYDOWN, WM_KEYUP, WM_SYSKEYDOWN, WM_SYSKEYUP};

// ══════════════════════════════════════════════════════════════════
// GLOBAL STATE (học từ 11old)
// ══════════════════════════════════════════════════════════════════
// NOTE: Windows callback không thể capture variables, phải dùng global static
// Thread-safe với Mutex

/// Global callback function được gọi khi có key event
/// Signature: fn(vk_code: i32, is_key_down: bool)
static mut GLOBAL_CALLBACK: Option<Arc<Mutex<Box<dyn Fn(i32, bool) + Send + 'static>>>> = None;

// ══════════════════════════════════════════════════════════════════
// LOW-LEVEL KEYBOARD HOOK
// ══════════════════════════════════════════════════════════════════

/// Low-level keyboard hook để capture tất cả keystrokes
/// 
/// Học từ 11old: LowLevelKeyboardHook.cs
/// - Dùng SetWindowsHookExW(WH_KEYBOARD_LL, ...)
/// - Callback là extern "system" fn
/// - Thread-safe với global state
/// - Cleanup trong Drop
pub struct LowLevelKeyboardHook {
    /// Hook handle từ Windows API
    hook_handle: Option<HHOOK>,
    
    /// Flag để track nếu hook đang active
    is_active: bool,
}

impl LowLevelKeyboardHook {
    /// Create new hook instance (chưa install)
    pub fn new() -> Self {
        Self {
            hook_handle: None,
            is_active: false,
        }
    }
    
    /// Start hook với callback function
    /// 
    /// Callback được gọi cho MỖI keystroke:
    /// - vk_code: Virtual key code (VK_xxx)
    /// - is_key_down: true = key down, false = key up
    /// 
    /// # Example
    /// ```
    /// let mut hook = LowLevelKeyboardHook::new();
    /// hook.start_hook(|vk_code, is_key_down| {
    ///     println!("Key: {} {}", vk_code, if is_key_down { "DOWN" } else { "UP" });
    /// })?;
    /// ```
    pub fn start_hook<F>(&mut self, callback: F) -> Result<(), String>
    where
        F: Fn(i32, bool) + Send + 'static,
    {
        if self.is_active {
            log::warn!("🔗 HOOK: Hook already active, stopping old hook first");
            self.stop_hook()?;
        }
        
        log::info!("🔗 HOOK: Starting low-level keyboard hook...");
        
        unsafe {
            // Store callback in global state
            GLOBAL_CALLBACK = Some(Arc::new(Mutex::new(Box::new(callback))));
            
            // Install hook
            // NOTE: hMod = None vì chúng ta dùng current process
            // dwThreadId = 0 để hook ALL threads system-wide
            let hook = SetWindowsHookExW(
                WINDOWS_HOOK_ID(WH_KEYBOARD_LL),
                Some(hook_callback_proc),
                None, // hMod - None for current process
                0,    // dwThreadId - 0 for all threads
            );
            
            match hook {
                Ok(h) if !h.is_invalid() => {
                    self.hook_handle = Some(h);
                    self.is_active = true;
                    log::info!("✅ HOOK: Low-level keyboard hook installed successfully");
                    log::info!("   HOOK: Handle = {:?}", h);
                    Ok(())
                }
                Ok(_) => {
                    let error = "Hook handle is invalid";
                    log::error!("❌ HOOK: {}", error);
                    Err(error.to_string())
                }
                Err(e) => {
                    let error = format!("Failed to install hook: {:?}", e);
                    log::error!("❌ HOOK: {}", error);
                    GLOBAL_CALLBACK = None; // Cleanup
                    Err(error)
                }
            }
        }
    }
    
    /// Stop hook và cleanup
    pub fn stop_hook(&mut self) -> Result<(), String> {
        if !self.is_active {
            log::debug!("🔗 HOOK: Hook not active, nothing to stop");
            return Ok(());
        }
        
        log::info!("🔗 HOOK: Stopping hook...");
        
        if let Some(hook) = self.hook_handle.take() {
            unsafe {
                match UnhookWindowsHookEx(hook) {
                    Ok(_) => {
                        self.is_active = false;
                        GLOBAL_CALLBACK = None; // Clear callback
                        log::info!("✅ HOOK: Hook removed successfully");
                        Ok(())
                    }
                    Err(e) => {
                        let error = format!("Failed to unhook: {:?}", e);
                        log::error!("❌ HOOK: {}", error);
                        Err(error)
                    }
                }
            }
        } else {
            Ok(())
        }
    }
    
    /// Check if hook is currently active
    pub fn is_active(&self) -> bool {
        self.is_active
    }
}

impl Default for LowLevelKeyboardHook {
    fn default() -> Self {
        Self::new()
    }
}

impl Drop for LowLevelKeyboardHook {
    fn drop(&mut self) {
        // Cleanup hook khi struct bị drop
        if self.is_active {
            log::info!("🔗 HOOK: Cleaning up hook in Drop");
            let _ = self.stop_hook();
        }
    }
}

// ══════════════════════════════════════════════════════════════════
// HOOK CALLBACK (học từ 11old)
// ══════════════════════════════════════════════════════════════════

/// Hook callback function được gọi bởi Windows cho MỖI keystroke
/// 
/// CRITICAL NOTES:
/// 1. PHẢI là `extern "system"` (Windows calling convention)
/// 2. KHÔNG THỂ capture variables → dùng global static
/// 3. PHẢI call CallNextHookEx để chain hooks
/// 4. PHẢI return LRESULT
/// 
/// Học từ 11old: LowLevelKeyboardHook.cs > HookCallback
unsafe extern "system" fn hook_callback_proc(
    ncode: i32,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    // CRITICAL: Log entry để verify hook được gọi (chỉ log 10 lần đầu)
    static mut HOOK_CALL_COUNT: u32 = 0;
    HOOK_CALL_COUNT += 1;
    if HOOK_CALL_COUNT <= 10 {
        log::info!("🔗 HOOK_CALLBACK: Called #{}, ncode={}", HOOK_CALL_COUNT, ncode);
    }
    
    // Only process if nCode >= 0 (HC_ACTION)
    if ncode >= 0 {
        // Extract keyboard info từ lparam
        let kbd_struct = *(lparam.0 as *const KBDLLHOOKSTRUCT);
        let vk_code = kbd_struct.vkCode as i32;
        
        // Determine if key down hay key up
        let is_key_down = wparam.0 == WM_KEYDOWN as usize || 
                         wparam.0 == WM_SYSKEYDOWN as usize;
        
        // Log key events (10 lần đầu)
        if HOOK_CALL_COUNT <= 10 {
            log::info!("🔗 HOOK_CALLBACK: VK={}, down={}", vk_code, is_key_down);
        }
        
        // Call Rust callback (thread-safe)
        if let Some(ref callback) = GLOBAL_CALLBACK {
            if let Ok(cb) = callback.lock() {
                cb(vk_code, is_key_down);
            } else {
                // Callback lock failed
                if HOOK_CALL_COUNT <= 3 {
                    log::error!("❌ HOOK_CALLBACK: Failed to lock callback!");
                }
            }
        } else {
            // No callback registered
            if HOOK_CALL_COUNT <= 3 {
                log::error!("❌ HOOK_CALLBACK: GLOBAL_CALLBACK is None!");
            }
        }
    }
    
    // CRITICAL: PHẢI call CallNextHookEx để chain hooks
    // Nếu không, các hooks khác sẽ không nhận được events
    CallNextHookEx(None, ncode, wparam, lparam)
}

// ══════════════════════════════════════════════════════════════════
// TESTS
// ══════════════════════════════════════════════════════════════════

#[cfg(test)]
mod tests {
    use super::*;
    use std::sync::{Arc, Mutex};
    use std::time::Duration;
    
    #[test]
    fn test_hook_creation() {
        let hook = LowLevelKeyboardHook::new();
        assert!(!hook.is_active());
        assert!(hook.hook_handle.is_none());
    }
    
    #[test]
    fn test_hook_default() {
        let hook = LowLevelKeyboardHook::default();
        assert!(!hook.is_active());
    }
    
    // NOTE: Cannot test actual hook installation in unit tests
    // because it requires message loop and real keyboard events
    // Will test in integration tests with real app
    
    #[test]
    fn test_callback_storage() {
        let called = Arc::new(Mutex::new(false));
        let called_clone = called.clone();
        
        let callback = move |_vk: i32, _down: bool| {
            *called_clone.lock().unwrap() = true;
        };
        
        // Verify callback can be stored in Arc<Mutex<>>
        let wrapped = Arc::new(Mutex::new(Box::new(callback) as Box<dyn Fn(i32, bool) + Send>));
        
        // Call callback
        if let Ok(cb) = wrapped.lock() {
            cb(0x41, true); // Simulate 'A' key down
        }
        
        assert!(*called.lock().unwrap());
    }
    
    #[test]
    fn test_stop_hook_when_not_active() {
        let mut hook = LowLevelKeyboardHook::new();
        // Should not error when stopping inactive hook
        assert!(hook.stop_hook().is_ok());
    }
}

// ══════════════════════════════════════════════════════════════════
// SAFETY NOTES (học từ 11old)
// ══════════════════════════════════════════════════════════════════
//
// 1. GLOBAL_CALLBACK:
//    - Dùng global static vì Windows callback không thể capture
//    - Thread-safe với Mutex
//    - Cleanup trong stop_hook() và Drop
//
// 2. Hook Callback:
//    - PHẢI là extern "system" fn
//    - PHẢI return CallNextHookEx
//    - Không được panic (sẽ crash app)
//    - Không được block lâu (ảnh hưởng toàn system)
//
// 3. Thread Safety:
//    - Hook callback chạy trên thread khác
//    - Callback được bảo vệ bởi Arc<Mutex<>>
//    - Lock phải release nhanh để tránh deadlock
//
// 4. Memory Management:
//    - Hook handle PHẢI được UnhookWindowsHookEx
//    - Cleanup trong Drop để tránh leak
//    - GLOBAL_CALLBACK PHẢI được clear
//
// 5. Performance:
//    - Hook callback được gọi CHO MỖI KEYSTROKE
//    - PHẢI xử lý nhanh (<1ms) để không lag keyboard
//    - Không được log nhiều trong callback
//
// ══════════════════════════════════════════════════════════════════
