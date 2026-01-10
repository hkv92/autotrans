/// Win32 Hotkey System - Module Exports
/// 
/// Architecture học từ 11old:
/// - types.rs: Type definitions & VK constants
/// - hook.rs: Low-level keyboard hook (WH_KEYBOARD_LL)
/// - pattern.rs: Pattern matching & normalization
/// - manager.rs: Smart session-based hotkey manager
///
/// NOTE: Windows-only module. Non-Windows platforms use tauri-plugin-global-shortcut.

// Type definitions (Phase 1 ✅)
pub mod types;

// Low-level keyboard hook (Phase 2 ✅)
pub mod hook;

// Smart hotkey manager (Phase 3 ✅)
pub mod manager;

// Pattern matching & normalization (Phase 4 ✅)
pub mod pattern;

// Re-export common types for convenience
pub use types::{
    ShortcutInfo,
    KeyEvent,
    // VK constants commonly used
    VK_LCONTROL, VK_RCONTROL,
    VK_LSHIFT, VK_RSHIFT,
    VK_LALT, VK_RALT,
    VK_LWIN, VK_RWIN,
    VK_F1, VK_F5, VK_F12,
    VK_SPACE, VK_RETURN, VK_ESCAPE,
    VK_VOLUME_MUTE, VK_VOLUME_DOWN, VK_VOLUME_UP,
    VK_MEDIA_PLAY_PAUSE,
    // Helper functions
    is_modifier_key,
    is_function_key,
    is_media_key,
};

// Re-export hook
pub use hook::LowLevelKeyboardHook;

// Re-export manager
pub use manager::{SmartHotkeyManager, ManagerStats};

// Re-export pattern functions
pub use pattern::{
    create_pattern,
    create_pattern_from_keys,
    vk_to_key_name,
    is_match,
    normalize_pattern,
    parse_shortcut_parts,
    format_pattern_display,
};

// Platform check - Chỉ compile trên Windows
#[cfg(not(target_os = "windows"))]
compile_error!("Win32 hotkey module requires Windows. Use tauri-plugin-global-shortcut on other platforms.");

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_module_exports() {
        // Test basic type creation
        let info = ShortcutInfo::new("test", "Ctrl+T", "ctrl+t");
        assert_eq!(info.name, "test");

        let event = KeyEvent::new(VK_F5, true);
        assert_eq!(event.vk_code, VK_F5);
    }

    #[test]
    fn test_vk_constants() {
        // Verify VK constants are accessible
        assert_eq!(VK_LCONTROL, 0xA2);
        assert_eq!(VK_F5, 0x74);
        assert_eq!(VK_SPACE, 0x20);
        assert_eq!(VK_VOLUME_MUTE, 173);
    }

    #[test]
    fn test_helper_functions() {
        assert!(is_modifier_key(VK_LCONTROL));
        assert!(is_function_key(VK_F5));
        assert!(is_media_key(VK_VOLUME_MUTE));
    }
    
    #[test]
    fn test_hook_export() {
        // Verify hook is accessible
        let hook = LowLevelKeyboardHook::new();
        assert!(!hook.is_active());
    }
    
    #[test]
    fn test_manager_export() {
        // Verify manager is accessible
        let manager = SmartHotkeyManager::new();
        assert!(!manager.is_paused());
        
        let stats = manager.get_stats();
        assert_eq!(stats.total_key_events, 0);
    }
}
