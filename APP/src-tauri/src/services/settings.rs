use serde::{Deserialize, Serialize};
use std::collections::HashMap;

fn default_popup_height() -> f64 {
    100.0
}

fn default_voice_overlay_bottom_offset() -> f64 {
    50.0
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct ShortcutBinding {
    pub id: String,
    pub name: String,
    pub description: String,
    pub default_binding: String,
    pub current_binding: String,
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

    // Voice-to-Text settings
    #[serde(default)]
    pub voice: Option<crate::services::voice_to_text::VoiceConfig>,

    // Voice overlay position (distance from bottom of screen in pixels)
    #[serde(default = "default_voice_overlay_bottom_offset")]
    pub voice_overlay_bottom_offset: f64,

    // Keyboard shortcuts (replaces translate_shortcut, replace_shortcut)
    #[serde(default)]
    pub bindings: HashMap<String, ShortcutBinding>,
}

impl Default for Settings {
    fn default() -> Self {
        let mut bindings = HashMap::new();

        // Voice hotkey (transcribe)
        bindings.insert(
            "transcribe".to_string(),
            ShortcutBinding {
                id: "transcribe".to_string(),
                name: "Voice Recording".to_string(),
                description: "Start/stop voice recording".to_string(),
                default_binding: "Ctrl+Space".to_string(),
                current_binding: "Ctrl+Space".to_string(),
            },
        );

        // Translate shortcut
        bindings.insert(
            "translate".to_string(),
            ShortcutBinding {
                id: "translate".to_string(),
                name: "Translate".to_string(),
                description: "Translate selected text".to_string(),
                default_binding: "Shift+Space".to_string(),
                current_binding: "Shift+Space".to_string(),
            },
        );

        // Replace shortcut
        bindings.insert(
            "replace".to_string(),
            ShortcutBinding {
                id: "replace".to_string(),
                name: "Replace".to_string(),
                description: "Replace selected text with translation".to_string(),
                default_binding: "Ctrl+Shift+R".to_string(),
                current_binding: "Ctrl+Shift+R".to_string(),
            },
        );

        // Cancel shortcut (escape during recording)
        bindings.insert(
            "cancel".to_string(),
            ShortcutBinding {
                id: "cancel".to_string(),
                name: "Cancel".to_string(),
                description: "Cancel current operation".to_string(),
                default_binding: "Escape".to_string(),
                current_binding: "Escape".to_string(),
            },
        );

        Self {
            primary_language: "vi".to_string(),
            secondary_language: "en".to_string(),
            translate_shortcut: "Shift+Space".to_string(),
            replace_shortcut: "Ctrl+Shift+R".to_string(),
            use_win32_hotkeys: Some(false),
            win32_translate_shortcut: Some("F5".to_string()),
            win32_replace_shortcut: Some("Shift+F5".to_string()),
            auto_close_seconds: 0,
            remember_position: true,
            popup_left: -1.0,
            popup_top: -1.0,
            popup_width: 300.0,
            popup_height: 100.0,
            pinned: true,
            locked: true,
            google_translate_endpoint: "https://translate.googleapis.com/translate_a/single"
                .to_string(),
            request_timeout_ms: 30000,
            app_version: "0.1.0".to_string(),
            autostart: true,
            voice: None,
            voice_overlay_bottom_offset: 50.0,
            bindings,
        }
    }
}

impl Settings {
    pub fn get_binding(&self, id: &str) -> Option<&ShortcutBinding> {
        self.bindings.get(id)
    }

    pub fn get_binding_mut(&mut self, id: &str) -> Option<&mut ShortcutBinding> {
        self.bindings.get_mut(id)
    }
}

/// Get bindings from settings (for use in hotkey.rs)
/// This reads from the store directly
pub fn get_bindings(app: &tauri::AppHandle) -> std::collections::HashMap<String, ShortcutBinding> {
    let settings = Settings::default();
    // Return default bindings for now - the actual settings are loaded via commands
    // In a full implementation, we'd read from the store here
    settings.bindings
}

/// Get a specific binding by ID
pub fn get_binding_by_id(app: &tauri::AppHandle, id: &str) -> Option<ShortcutBinding> {
    let settings = Settings::default();
    settings.bindings.get(id).cloned()
}

/// Get default bindings
pub fn get_default_bindings() -> std::collections::HashMap<String, ShortcutBinding> {
    let settings = Settings::default();
    settings.bindings
}

/// Load full settings from app (helper for commands)
/// This is a placeholder - actual implementation reads from store
pub fn load_settings(app: &tauri::AppHandle) -> Settings {
    let _ = app;
    Settings::default()
}

/// Save settings to app (helper for commands)
/// This is a placeholder - actual implementation writes to store  
pub fn save_settings_to_app(app: &tauri::AppHandle, settings: Settings) -> Result<(), String> {
    let _ = app;
    let _ = settings;
    // Actual save happens via commands::settings::save_settings
    Ok(())
}
