/// Win32 Hotkey System - Type Definitions
/// Học từ: 11old\Models\SmartHotkeyModels.cs
/// Học từ: 11old\Infrastructure\LowLevelKeyboardHook.cs

use std::time::Instant;

/// Thông tin về một shortcut đã đăng ký
#[derive(Debug, Clone)]
pub struct ShortcutInfo {
    /// Tên shortcut (e.g., "translate", "replace")
    pub name: String,
    
    /// Shortcut text gốc (e.g., "Ctrl+T", "Double Space", "Phím 173")
    pub shortcut_text: String,
    
    /// Pattern đã normalize để matching (e.g., "Ctrl+T" → "ctrl+t")
    pub pattern: String,
    
    /// Thời điểm đăng ký
    pub registered_at: Instant,
    
    /// Có enabled không
    pub is_enabled: bool,
}

impl ShortcutInfo {
    pub fn new(name: &str, shortcut_text: &str, pattern: &str) -> Self {
        Self {
            name: name.to_string(),
            shortcut_text: shortcut_text.to_string(),
            pattern: pattern.to_string(),
            registered_at: Instant::now(),
            is_enabled: true,
        }
    }
}

/// Key event từ keyboard hook
#[derive(Debug, Clone)]
pub struct KeyEvent {
    /// Virtual key code (VK_xxx)
    pub vk_code: i32,
    
    /// Key down (true) hay key up (false)
    pub is_key_down: bool,
    
    /// Timestamp của event
    pub timestamp: Instant,
}

impl KeyEvent {
    pub fn new(vk_code: i32, is_key_down: bool) -> Self {
        Self {
            vk_code,
            is_key_down,
            timestamp: Instant::now(),
        }
    }
}

// ══════════════════════════════════════════════════════════════════
// WINDOWS API CONSTANTS (học từ 11old)
// ══════════════════════════════════════════════════════════════════

/// Hook type for low-level keyboard hook
pub const WH_KEYBOARD_LL: i32 = 13;

/// Window messages cho keyboard events
pub const WM_KEYDOWN: u32 = 0x0100;
pub const WM_KEYUP: u32 = 0x0101;
pub const WM_SYSKEYDOWN: u32 = 0x0104;
pub const WM_SYSKEYUP: u32 = 0x0105;

// ══════════════════════════════════════════════════════════════════
// VIRTUAL KEY CODES (học từ 11old)
// Comprehensive mapping cho tất cả phím
// ══════════════════════════════════════════════════════════════════

/// Modifier keys (Left/Right variants)
pub const VK_LCONTROL: i32 = 0xA2;
pub const VK_RCONTROL: i32 = 0xA3;
pub const VK_LSHIFT: i32 = 0xA0;
pub const VK_RSHIFT: i32 = 0xA1;
pub const VK_LALT: i32 = 0xA4;
pub const VK_RALT: i32 = 0xA5;
pub const VK_LWIN: i32 = 0x5B;
pub const VK_RWIN: i32 = 0x5C;

/// Function keys F1-F24
pub const VK_F1: i32 = 0x70;
pub const VK_F2: i32 = 0x71;
pub const VK_F3: i32 = 0x72;
pub const VK_F4: i32 = 0x73;
pub const VK_F5: i32 = 0x74;
pub const VK_F6: i32 = 0x75;
pub const VK_F7: i32 = 0x76;
pub const VK_F8: i32 = 0x77;
pub const VK_F9: i32 = 0x78;
pub const VK_F10: i32 = 0x79;
pub const VK_F11: i32 = 0x7A;
pub const VK_F12: i32 = 0x7B;
pub const VK_F13: i32 = 0x7C;
pub const VK_F14: i32 = 0x7D;
pub const VK_F15: i32 = 0x7E;
pub const VK_F16: i32 = 0x7F;
pub const VK_F17: i32 = 0x80;
pub const VK_F18: i32 = 0x81;
pub const VK_F19: i32 = 0x82;
pub const VK_F20: i32 = 0x83;
pub const VK_F21: i32 = 0x84;
pub const VK_F22: i32 = 0x85;
pub const VK_F23: i32 = 0x86;
pub const VK_F24: i32 = 0x87;

/// Special keys
pub const VK_SPACE: i32 = 0x20;
pub const VK_RETURN: i32 = 0x0D;
pub const VK_ESCAPE: i32 = 0x1B;
pub const VK_BACK: i32 = 0x08;
pub const VK_DELETE: i32 = 0x2E;
pub const VK_INSERT: i32 = 0x2D;
pub const VK_HOME: i32 = 0x24;
pub const VK_END: i32 = 0x23;
pub const VK_PRIOR: i32 = 0x21;  // PageUp
pub const VK_NEXT: i32 = 0x22;   // PageDown
pub const VK_TAB: i32 = 0x09;

/// Arrow keys
pub const VK_LEFT: i32 = 0x25;
pub const VK_UP: i32 = 0x26;
pub const VK_RIGHT: i32 = 0x27;
pub const VK_DOWN: i32 = 0x28;

/// Media keys (học từ 11old - support Phím 173-183)
pub const VK_VOLUME_MUTE: i32 = 0xAD;      // 173 - Phím 173
pub const VK_VOLUME_DOWN: i32 = 0xAE;      // 174 - Phím 174
pub const VK_VOLUME_UP: i32 = 0xAF;        // 175 - Phím 175
pub const VK_MEDIA_NEXT_TRACK: i32 = 0xB0; // 176 - Phím 176
pub const VK_MEDIA_PREV_TRACK: i32 = 0xB1; // 177 - Phím 177
pub const VK_MEDIA_STOP: i32 = 0xB2;       // 178 - Phím 178
pub const VK_MEDIA_PLAY_PAUSE: i32 = 0xB3; // 179 - Phím 179

/// Browser keys (học từ 11old - support Phím 166-172)
pub const VK_BROWSER_BACK: i32 = 0xA6;        // 166 - Phím 166
pub const VK_BROWSER_FORWARD: i32 = 0xA7;     // 167 - Phím 167
pub const VK_BROWSER_REFRESH: i32 = 0xA8;     // 168 - Phím 168
pub const VK_BROWSER_STOP: i32 = 0xA9;        // 169 - Phím 169
pub const VK_BROWSER_SEARCH: i32 = 0xAA;      // 170 - Phím 170
pub const VK_BROWSER_FAVORITES: i32 = 0xAB;   // 171 - Phím 171
pub const VK_BROWSER_HOME: i32 = 0xAC;        // 172 - Phím 172

/// Application keys (học từ 11old - support Phím 180-183)
pub const VK_LAUNCH_MAIL: i32 = 0xB4;         // 180 - Phím 180
pub const VK_LAUNCH_MEDIA_SELECT: i32 = 0xB5; // 181 - Phím 181
pub const VK_LAUNCH_APP1: i32 = 0xB6;         // 182 - Phím 182
pub const VK_LAUNCH_APP2: i32 = 0xB7;         // 183 - Phím 183

/// Numpad keys
pub const VK_NUMPAD0: i32 = 0x60;
pub const VK_NUMPAD1: i32 = 0x61;
pub const VK_NUMPAD2: i32 = 0x62;
pub const VK_NUMPAD3: i32 = 0x63;
pub const VK_NUMPAD4: i32 = 0x64;
pub const VK_NUMPAD5: i32 = 0x65;
pub const VK_NUMPAD6: i32 = 0x66;
pub const VK_NUMPAD7: i32 = 0x67;
pub const VK_NUMPAD8: i32 = 0x68;
pub const VK_NUMPAD9: i32 = 0x69;
pub const VK_MULTIPLY: i32 = 0x6A;
pub const VK_ADD: i32 = 0x6B;
pub const VK_SEPARATOR: i32 = 0x6C;
pub const VK_SUBTRACT: i32 = 0x6D;
pub const VK_DECIMAL: i32 = 0x6E;
pub const VK_DIVIDE: i32 = 0x6F;

// ══════════════════════════════════════════════════════════════════
// HELPER FUNCTIONS
// ══════════════════════════════════════════════════════════════════

/// Check if VK code is a modifier key
pub fn is_modifier_key(vk_code: i32) -> bool {
    matches!(
        vk_code,
        VK_LCONTROL | VK_RCONTROL | VK_LSHIFT | VK_RSHIFT | 
        VK_LALT | VK_RALT | VK_LWIN | VK_RWIN
    )
}

/// Check if VK code is a function key (F1-F24)
pub fn is_function_key(vk_code: i32) -> bool {
    (VK_F1..=VK_F24).contains(&vk_code)
}

/// Check if VK code is a letter (A-Z)
pub fn is_letter_key(vk_code: i32) -> bool {
    (0x41..=0x5A).contains(&vk_code)
}

/// Check if VK code is a number (0-9)
pub fn is_number_key(vk_code: i32) -> bool {
    (0x30..=0x39).contains(&vk_code)
}

/// Check if VK code is a media key
pub fn is_media_key(vk_code: i32) -> bool {
    matches!(
        vk_code,
        VK_VOLUME_MUTE | VK_VOLUME_DOWN | VK_VOLUME_UP |
        VK_MEDIA_NEXT_TRACK | VK_MEDIA_PREV_TRACK | 
        VK_MEDIA_STOP | VK_MEDIA_PLAY_PAUSE
    )
}

/// Check if VK code is a browser key
pub fn is_browser_key(vk_code: i32) -> bool {
    matches!(
        vk_code,
        VK_BROWSER_BACK | VK_BROWSER_FORWARD | VK_BROWSER_REFRESH |
        VK_BROWSER_STOP | VK_BROWSER_SEARCH | VK_BROWSER_FAVORITES |
        VK_BROWSER_HOME
    )
}

/// Check if VK code is a special key (học từ 11old)
pub fn is_special_key(vk_code: i32) -> bool {
    is_media_key(vk_code) || is_browser_key(vk_code)
}

// ══════════════════════════════════════════════════════════════════
// TESTS
// ══════════════════════════════════════════════════════════════════

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_shortcut_info_creation() {
        let info = ShortcutInfo::new("test", "Ctrl+T", "ctrl+t");
        assert_eq!(info.name, "test");
        assert_eq!(info.shortcut_text, "Ctrl+T");
        assert_eq!(info.pattern, "ctrl+t");
        assert!(info.is_enabled);
    }

    #[test]
    fn test_key_event_creation() {
        let event = KeyEvent::new(0x41, true); // 'A' key down
        assert_eq!(event.vk_code, 0x41);
        assert!(event.is_key_down);
    }

    #[test]
    fn test_is_modifier_key() {
        assert!(is_modifier_key(VK_LCONTROL));
        assert!(is_modifier_key(VK_RSHIFT));
        assert!(is_modifier_key(VK_LALT));
        assert!(!is_modifier_key(0x41)); // 'A' is not a modifier
    }

    #[test]
    fn test_is_function_key() {
        assert!(is_function_key(VK_F1));
        assert!(is_function_key(VK_F12));
        assert!(is_function_key(VK_F24));
        assert!(!is_function_key(0x41)); // 'A' is not a function key
    }

    #[test]
    fn test_is_letter_key() {
        assert!(is_letter_key(0x41)); // 'A'
        assert!(is_letter_key(0x5A)); // 'Z'
        assert!(!is_letter_key(0x30)); // '0' is not a letter
    }

    #[test]
    fn test_is_media_key() {
        assert!(is_media_key(VK_VOLUME_MUTE));
        assert!(is_media_key(VK_MEDIA_PLAY_PAUSE));
        assert!(!is_media_key(0x41)); // 'A' is not a media key
    }

    #[test]
    fn test_media_key_codes() {
        // Verify media key codes match 11old
        assert_eq!(VK_VOLUME_MUTE, 173);
        assert_eq!(VK_VOLUME_DOWN, 174);
        assert_eq!(VK_VOLUME_UP, 175);
        assert_eq!(VK_MEDIA_NEXT_TRACK, 176);
        assert_eq!(VK_MEDIA_PREV_TRACK, 177);
    }
}
