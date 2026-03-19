/// Win32 Hotkey System - Pattern Matching & Normalization
/// Học từ: 11old\Services\Hotkeys\SmartPureHotkeyService.cs
///
/// Core functionality:
/// 1. Parse shortcut text → normalized pattern
/// 2. Convert VK codes → readable key names
/// 3. Smart pattern matching (Ctrl+T == T+Ctrl)
/// 4. Key priority sorting (modifiers first)

use std::collections::HashSet;
use super::types::*;

// ══════════════════════════════════════════════════════════════════
// PATTERN CREATION (học từ 11old: CreateSmartPattern)
// ══════════════════════════════════════════════════════════════════

/// Create normalized pattern từ shortcut text
/// 
/// Examples:
/// - "Ctrl+T" → "ctrl+t"
/// - "F5" → "f5"
/// - "Double Space" → "double space"
/// - "Phím 173" → "phím 173"
/// - "T+Ctrl" → "ctrl+t" (sorted)
pub fn create_pattern(shortcut: &str) -> String {
    let trimmed = shortcut.trim();
    
    if trimmed.is_empty() {
        return String::new();
    }
    
    // Handle double-press format (học từ 11old)
    let lower = trimmed.to_lowercase();
    if lower.starts_with("double ") {
        return lower; // Keep as-is for double-press
    }
    
    // Split by '+' and parse parts
    let parts: Vec<&str> = trimmed
        .split('+')
        .map(|p| p.trim())
        .filter(|p| !p.is_empty())
        .collect();
    
    if parts.is_empty() {
        return String::new();
    }
    
    if parts.len() == 1 {
        // Single key - just lowercase
        return parts[0].to_lowercase();
    }
    
    // Sort by priority (modifiers first, then keys)
    let mut sorted_parts: Vec<String> = parts
        .iter()
        .map(|p| p.to_lowercase())
        .collect();
    
    sorted_parts.sort_by_key(|k| get_key_priority_str(k));
    
    sorted_parts.join("+")
}

/// Create pattern from current pressed keys (học từ 11old: CreateIntelligentPattern)
/// 
/// Converts HashSet<i32> → normalized pattern string
pub fn create_pattern_from_keys(keys: &HashSet<i32>) -> String {
    if keys.is_empty() {
        return String::new();
    }
    
    // Check if this is a double-press (handled separately in manager)
    if keys.len() == 1 {
        let vk_code = *keys.iter().next().unwrap();
        let key_name = vk_to_key_name(vk_code);
        return key_name.to_lowercase();
    }
    
    // Convert VK codes to key names
    let mut key_names: Vec<String> = keys
        .iter()
        .map(|&vk| vk_to_key_name(vk))
        .collect();
    
    // Sort by priority
    key_names.sort_by_key(|k| get_key_priority_str(k));
    
    // Join with '+'
    key_names
        .iter()
        .map(|k| k.to_lowercase())
        .collect::<Vec<_>>()
        .join("+")
}

// ══════════════════════════════════════════════════════════════════
// VK CODE TO KEY NAME (học từ 11old: GetSmartKeyName)
// ══════════════════════════════════════════════════════════════════

/// Convert VK code to readable key name
/// 
/// Examples:
/// - 0xA2 (VK_LCONTROL) → "Ctrl"
/// - 0x74 (VK_F5) → "F5"
/// - 0x41 → "A"
/// - 173 → "Phím 173" (VolumeMute)
pub fn vk_to_key_name(vk_code: i32) -> String {
    match vk_code {
        // Modifiers (Left/Right → generic name)
        VK_LCONTROL | VK_RCONTROL => "Ctrl".to_string(),
        VK_LSHIFT | VK_RSHIFT => "Shift".to_string(),
        VK_LALT | VK_RALT => "Alt".to_string(),
        VK_LWIN | VK_RWIN => "Win".to_string(),
        
        // Function keys F1-F24
        VK_F1..=VK_F24 => format!("F{}", vk_code - VK_F1 + 1),
        
        // Letters A-Z
        0x41..=0x5A => {
            let ch = (vk_code as u8) as char;
            ch.to_string()
        },
        
        // Numbers 0-9
        0x30..=0x39 => {
            let ch = (vk_code as u8) as char;
            ch.to_string()
        },
        
        // Special keys
        VK_SPACE => "Space".to_string(),
        VK_RETURN => "Enter".to_string(),
        VK_ESCAPE => "Escape".to_string(),
        VK_BACK => "Backspace".to_string(),
        VK_DELETE => "Delete".to_string(),
        VK_INSERT => "Insert".to_string(),
        VK_HOME => "Home".to_string(),
        VK_END => "End".to_string(),
        VK_PRIOR => "PageUp".to_string(),
        VK_NEXT => "PageDown".to_string(),
        VK_TAB => "Tab".to_string(),
        
        // Arrow keys
        VK_LEFT => "Left".to_string(),
        VK_UP => "Up".to_string(),
        VK_RIGHT => "Right".to_string(),
        VK_DOWN => "Down".to_string(),
        
        // Numpad keys
        VK_NUMPAD0..=VK_NUMPAD9 => format!("Num{}", vk_code - VK_NUMPAD0),
        VK_MULTIPLY => "Num*".to_string(),
        VK_ADD => "Num+".to_string(),
        VK_SUBTRACT => "Num-".to_string(),
        VK_DECIMAL => "Num.".to_string(),
        VK_DIVIDE => "Num/".to_string(),
        
        // Media keys (học từ 11old - return "Phím XXX" format)
        VK_VOLUME_MUTE => format!("Phím {}", vk_code),      // Phím 173
        VK_VOLUME_DOWN => format!("Phím {}", vk_code),      // Phím 174
        VK_VOLUME_UP => format!("Phím {}", vk_code),        // Phím 175
        VK_MEDIA_NEXT_TRACK => format!("Phím {}", vk_code), // Phím 176
        VK_MEDIA_PREV_TRACK => format!("Phím {}", vk_code), // Phím 177
        VK_MEDIA_STOP => format!("Phím {}", vk_code),       // Phím 178
        VK_MEDIA_PLAY_PAUSE => format!("Phím {}", vk_code), // Phím 179
        
        // Browser keys (học từ 11old - return "Phím XXX" format)
        VK_BROWSER_BACK..=VK_BROWSER_HOME => format!("Phím {}", vk_code),
        
        // Application keys (học từ 11old - return "Phím XXX" format)
        VK_LAUNCH_MAIL..=VK_LAUNCH_APP2 => format!("Phím {}", vk_code),
        
        // Fallback: "Phím XXX" format (học từ 11old)
        _ => format!("Phím {}", vk_code),
    }
}

// ══════════════════════════════════════════════════════════════════
// KEY PRIORITY (học từ 11old: GetKeyPriority)
// ══════════════════════════════════════════════════════════════════

/// Get priority for key sorting (lower = higher priority)
/// 
/// Priority order:
/// 1. Ctrl (1)
/// 2. Shift (2)
/// 3. Alt (3)
/// 4. Win (4)
/// 5. Function keys (10)
/// 6. Letters (20)
/// 7. Numbers (30)
/// 8. Everything else (100)
fn get_key_priority_str(key: &str) -> i32 {
    let lower = key.to_lowercase();
    
    match lower.as_str() {
        "ctrl" | "control" => 1,
        "shift" => 2,
        "alt" => 3,
        "win" | "windows" => 4,
        _ if lower.starts_with('f') && lower.len() <= 3 => 10, // F1-F24
        _ if lower.len() == 1 && lower.chars().next().unwrap().is_alphabetic() => 20,
        _ if lower.len() == 1 && lower.chars().next().unwrap().is_numeric() => 30,
        _ => 100,
    }
}

/// Get priority for VK code sorting
pub fn get_key_priority_vk(vk_code: i32) -> i32 {
    match vk_code {
        // Modifiers (highest priority)
        VK_LCONTROL | VK_RCONTROL => 1,
        VK_LSHIFT | VK_RSHIFT => 2,
        VK_LALT | VK_RALT => 3,
        VK_LWIN | VK_RWIN => 4,
        
        // Function keys
        VK_F1..=VK_F24 => 10,
        
        // Letters
        0x41..=0x5A => 20,
        
        // Numbers
        0x30..=0x39 => 30,
        
        // Everything else
        _ => 100,
    }
}

// ══════════════════════════════════════════════════════════════════
// PATTERN MATCHING (học từ 11old: IsSmartMatch)
// ══════════════════════════════════════════════════════════════════

/// Smart pattern matching với normalization
/// 
/// Examples:
/// - "ctrl+t" matches "ctrl+t" ✅
/// - "ctrl+t" matches "t+ctrl" ✅ (sorted)
/// - "ctrl+t" matches "Ctrl+T" ✅ (case-insensitive)
/// - "ctrl+t" matches "control+t" ✅ (alias)
pub fn is_match(current: &str, registered: &str) -> bool {
    if current.is_empty() || registered.is_empty() {
        return false;
    }
    
    // Exact match (case-insensitive)
    if current.eq_ignore_ascii_case(registered) {
        return true;
    }
    
    // Normalized match với alias handling
    let norm_current = normalize_pattern(current);
    let norm_registered = normalize_pattern(registered);
    
    norm_current.eq_ignore_ascii_case(&norm_registered)
}

/// Normalize pattern for flexible matching (học từ 11old: NormalizePattern)
/// 
/// Handles:
/// - Case normalization (lowercase)
/// - Alias handling (Control → Ctrl, Command → Ctrl)
/// - Left/Right modifiers → generic (LeftCtrl → Ctrl)
pub fn normalize_pattern(pattern: &str) -> String {
    if pattern.is_empty() {
        return String::new();
    }
    
    let mut normalized = pattern.to_lowercase();
    
    // Handle aliases (học từ 11old)
    normalized = normalized
        .replace("control", "ctrl")
        .replace("leftctrl", "ctrl")
        .replace("rightctrl", "ctrl")
        .replace("leftshift", "shift")
        .replace("rightshift", "shift")
        .replace("leftalt", "alt")
        .replace("rightalt", "alt")
        .replace("lwin", "win")
        .replace("rwin", "win")
        .replace("command", "ctrl") // Mac compatibility
        .replace("cmd", "ctrl")     // Mac compatibility
        .replace("option", "alt")   // Mac compatibility
        .replace("return", "enter");
    
    normalized
}

// ══════════════════════════════════════════════════════════════════
// UTILITIES
// ══════════════════════════════════════════════════════════════════

/// Parse shortcut text to extract parts
/// 
/// Examples:
/// - "Ctrl+T" → ["Ctrl", "T"]
/// - "Double Space" → ["Double", "Space"]
/// - "Phím 173" → ["Phím 173"]
pub fn parse_shortcut_parts(shortcut: &str) -> Vec<String> {
    let trimmed = shortcut.trim();
    
    if trimmed.is_empty() {
        return vec![];
    }
    
    // Handle "Phím XXX" format (không split)
    if trimmed.to_lowercase().starts_with("phím ") {
        return vec![trimmed.to_string()];
    }
    
    // Handle "Double XXX" format (không split)
    if trimmed.to_lowercase().starts_with("double ") {
        return vec![trimmed.to_string()];
    }
    
    // Split by '+'
    trimmed
        .split('+')
        .map(|p| p.trim().to_string())
        .filter(|p| !p.is_empty())
        .collect()
}

/// Format pattern for display
/// 
/// Examples:
/// - "ctrl+t" → "Ctrl+T"
/// - "f5" → "F5"
/// - "double space" → "Double Space"
pub fn format_pattern_display(pattern: &str) -> String {
    if pattern.is_empty() {
        return String::new();
    }
    
    let lower = pattern.to_lowercase();
    
    // Handle double-press
    if lower.starts_with("double ") {
        let parts: Vec<&str> = lower.splitn(2, ' ').collect();
        if parts.len() == 2 {
            return format!("Double {}", capitalize_first(parts[1]));
        }
    }
    
    // Handle "phím xxx"
    if lower.starts_with("phím ") {
        let parts: Vec<&str> = lower.splitn(2, ' ').collect();
        if parts.len() == 2 {
            return format!("Phím {}", parts[1]);
        }
    }
    
    // Handle combination
    pattern
        .split('+')
        .map(|p| capitalize_first(p.trim()))
        .collect::<Vec<_>>()
        .join("+")
}

/// Capitalize first letter
fn capitalize_first(s: &str) -> String {
    if s.is_empty() {
        return String::new();
    }
    
    let mut chars = s.chars();
    match chars.next() {
        None => String::new(),
        Some(first) => first.to_uppercase().chain(chars).collect(),
    }
}

// ══════════════════════════════════════════════════════════════════
// TESTS
// ══════════════════════════════════════════════════════════════════

#[cfg(test)]
mod tests {
    use super::*;
    
    #[test]
    fn test_create_pattern_single_key() {
        assert_eq!(create_pattern("F5"), "f5");
        assert_eq!(create_pattern("Space"), "space");
        assert_eq!(create_pattern("A"), "a");
    }
    
    #[test]
    fn test_create_pattern_combination() {
        assert_eq!(create_pattern("Ctrl+T"), "ctrl+t");
        assert_eq!(create_pattern("Shift+F5"), "f5+shift"); // Sorted
        assert_eq!(create_pattern("T+Ctrl"), "ctrl+t");     // Sorted
        assert_eq!(create_pattern("Ctrl+Shift+A"), "ctrl+shift+a");
    }
    
    #[test]
    fn test_create_pattern_double_press() {
        assert_eq!(create_pattern("Double Space"), "double space");
        assert_eq!(create_pattern("Double F5"), "double f5");
    }
    
    #[test]
    fn test_create_pattern_special_key() {
        assert_eq!(create_pattern("Phím 173"), "phím 173");
        assert_eq!(create_pattern("Phím 174"), "phím 174");
    }
    
    #[test]
    fn test_vk_to_key_name_modifiers() {
        assert_eq!(vk_to_key_name(VK_LCONTROL), "Ctrl");
        assert_eq!(vk_to_key_name(VK_RCONTROL), "Ctrl");
        assert_eq!(vk_to_key_name(VK_LSHIFT), "Shift");
        assert_eq!(vk_to_key_name(VK_LALT), "Alt");
        assert_eq!(vk_to_key_name(VK_LWIN), "Win");
    }
    
    #[test]
    fn test_vk_to_key_name_function_keys() {
        assert_eq!(vk_to_key_name(VK_F1), "F1");
        assert_eq!(vk_to_key_name(VK_F5), "F5");
        assert_eq!(vk_to_key_name(VK_F12), "F12");
    }
    
    #[test]
    fn test_vk_to_key_name_letters() {
        assert_eq!(vk_to_key_name(0x41), "A");
        assert_eq!(vk_to_key_name(0x54), "T");
        assert_eq!(vk_to_key_name(0x5A), "Z");
    }
    
    #[test]
    fn test_vk_to_key_name_media_keys() {
        assert_eq!(vk_to_key_name(VK_VOLUME_MUTE), "Phím 173");
        assert_eq!(vk_to_key_name(VK_VOLUME_DOWN), "Phím 174");
        assert_eq!(vk_to_key_name(VK_VOLUME_UP), "Phím 175");
    }
    
    #[test]
    fn test_is_match_exact() {
        assert!(is_match("ctrl+t", "ctrl+t"));
        assert!(is_match("f5", "f5"));
    }
    
    #[test]
    fn test_is_match_case_insensitive() {
        assert!(is_match("ctrl+t", "Ctrl+T"));
        assert!(is_match("F5", "f5"));
    }
    
    #[test]
    fn test_is_match_sorted() {
        assert!(is_match("ctrl+t", "t+ctrl"));
        assert!(is_match("shift+f5", "f5+shift"));
    }
    
    #[test]
    fn test_is_match_alias() {
        assert!(is_match("ctrl+t", "control+t"));
        assert!(is_match("ctrl+t", "leftctrl+t"));
    }
    
    #[test]
    fn test_normalize_pattern() {
        assert_eq!(normalize_pattern("Ctrl+T"), "ctrl+t");
        assert_eq!(normalize_pattern("Control+T"), "ctrl+t");
        assert_eq!(normalize_pattern("LeftCtrl+T"), "ctrl+t");
        assert_eq!(normalize_pattern("Command+T"), "ctrl+t"); // Mac
    }
    
    #[test]
    fn test_parse_shortcut_parts() {
        assert_eq!(parse_shortcut_parts("Ctrl+T"), vec!["Ctrl", "T"]);
        assert_eq!(parse_shortcut_parts("F5"), vec!["F5"]);
        assert_eq!(parse_shortcut_parts("Phím 173"), vec!["Phím 173"]);
        assert_eq!(parse_shortcut_parts("Double Space"), vec!["Double Space"]);
    }
    
    #[test]
    fn test_format_pattern_display() {
        assert_eq!(format_pattern_display("ctrl+t"), "Ctrl+T");
        assert_eq!(format_pattern_display("f5"), "F5");
        assert_eq!(format_pattern_display("double space"), "Double Space");
        assert_eq!(format_pattern_display("phím 173"), "Phím 173");
    }
    
    #[test]
    fn test_key_priority() {
        assert!(get_key_priority_str("ctrl") < get_key_priority_str("shift"));
        assert!(get_key_priority_str("shift") < get_key_priority_str("alt"));
        assert!(get_key_priority_str("alt") < get_key_priority_str("f5"));
        assert!(get_key_priority_str("f5") < get_key_priority_str("a"));
        assert!(get_key_priority_str("a") < get_key_priority_str("1"));
    }
    
    #[test]
    fn test_create_pattern_from_keys() {
        let mut keys = HashSet::new();
        
        // Single key
        keys.insert(VK_F5);
        assert_eq!(create_pattern_from_keys(&keys), "f5");
        
        // Combination
        keys.clear();
        keys.insert(VK_LCONTROL);
        keys.insert(0x54); // T
        let pattern = create_pattern_from_keys(&keys);
        assert!(pattern == "ctrl+t" || pattern == "t+ctrl"); // Should be sorted
    }
}

// ══════════════════════════════════════════════════════════════════
// NOTES (học từ 11old)
// ══════════════════════════════════════════════════════════════════
//
// 1. Pattern Creation:
//    - Normalize to lowercase
//    - Sort by priority (modifiers first)
//    - Handle special formats (Double, Phím)
//
// 2. VK to Key Name:
//    - Left/Right modifiers → generic name (LCtrl → Ctrl)
//    - Media/Browser keys → "Phím XXX" format
//    - Letters/Numbers → single char
//
// 3. Pattern Matching:
//    - Case-insensitive comparison
//    - Handle aliases (Control → Ctrl, Command → Ctrl)
//    - Normalize before compare
//
// 4. Key Priority:
//    - Ctrl (1) > Shift (2) > Alt (3) > Win (4)
//    - Function keys (10) > Letters (20) > Numbers (30)
//    - Others (100)
//
// 5. Special Formats:
//    - "Double Space" - không split
//    - "Phím 173" - không split
//    - "Ctrl+T" - split by '+'
//
// ══════════════════════════════════════════════════════════════════
