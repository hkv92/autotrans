use serde::{Deserialize, Serialize};

fn default_popup_height() -> f64 {
    100.0
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Settings {
    // Smart translation properties
    pub primary_language: String,
    pub secondary_language: String,
    
    // Hotkeys (Plugin-based)
    pub translate_shortcut: String,
    pub replace_shortcut: String,
    
    // Win32 Hotkeys (Windows-only, optional)
    #[serde(default)]
    pub use_win32_hotkeys: Option<bool>,
    #[serde(default)]
    pub win32_translate_shortcut: Option<String>,
    #[serde(default)]
    pub win32_replace_shortcut: Option<String>,
    
    // Popup behavior
    pub auto_close_seconds: u32,
    pub remember_position: bool,
    
    // Popup position and size
    pub popup_left: f64,
    pub popup_top: f64,
    pub popup_width: f64,
    #[serde(default = "default_popup_height")]
    pub popup_height: f64,
    
    // Popup UI state
    pub pinned: bool,
    pub locked: bool,
    
    // API settings
    pub google_translate_endpoint: String,
    pub request_timeout_ms: u32,
    
    // App version
    pub app_version: String,
    
    // Autostart
    #[serde(default)]
    pub autostart: bool,
}

impl Default for Settings {
    fn default() -> Self {
        Self {
            primary_language: "vi".to_string(),
            secondary_language: "en".to_string(),
            translate_shortcut: "Ctrl+Space".to_string(),
            replace_shortcut: "Shift+Space".to_string(),
            use_win32_hotkeys: Some(false),
            win32_translate_shortcut: Some("F5".to_string()),
            win32_replace_shortcut: Some("Shift+F5".to_string()),
            auto_close_seconds: 0,
            remember_position: true,  // Always remember position (hardcoded)
            popup_left: -1.0,  // -1 means center
            popup_top: -1.0,   // -1 means center
            popup_width: 300.0,
            popup_height: 100.0,
            pinned: false,  // Not pinned by default (hardcoded)
            locked: true,   // Always locked by default (hardcoded)
            google_translate_endpoint: "https://translate.googleapis.com/translate_a/single".to_string(),
            request_timeout_ms: 30000,
            app_version: "0.1.0".to_string(),
            autostart: true,
        }
    }
}
