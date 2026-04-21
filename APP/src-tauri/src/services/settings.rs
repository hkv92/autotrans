use serde::{Deserialize, Serialize};
use std::collections::HashMap;

fn default_popup_height() -> f64 {
    100.0
}

fn default_voice_overlay_bottom_offset() -> f64 {
    50.0
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct ShortcutBinding {
    pub id: String,
    pub name: String,
    pub description: String,
    pub default_binding: String,
    pub current_binding: String,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
#[allow(non_snake_case)] // Field names intentionally match frontend camelCase (serde rename)
pub struct Settings {
    // Smart translation properties
    pub primaryLanguage: String,
    pub secondaryLanguage: String,

    // Hotkeys (Plugin-based)
    pub translateShortcut: String,
    pub replaceShortcut: String,

    // Win32 Hotkeys (Windows-only, optional)
    #[serde(default)]
    pub useWin32Hotkeys: Option<bool>,
    #[serde(default)]
    pub win32TranslateShortcut: Option<String>,
    #[serde(default)]
    pub win32ReplaceShortcut: Option<String>,

    // Popup behavior
    pub autoCloseSeconds: u32,
    pub rememberPosition: bool,

    // Popup position and size
    pub popupLeft: f64,
    pub popupTop: f64,
    pub popupWidth: f64,
    #[serde(default = "default_popup_height")]
    pub popupHeight: f64,

    // Popup UI state
    pub pinned: bool,
    pub locked: bool,

    // API settings
    pub googleTranslateEndpoint: String,
    pub requestTimeoutMs: u32,

    // App version
    pub appVersion: String,

    // Autostart
    #[serde(default)]
    pub autostart: bool,

    // Voice-to-Text settings
    #[serde(default)]
    pub voice: Option<crate::services::voice_to_text::VoiceConfig>,

    // Voice overlay position (distance from bottom of screen in pixels)
    #[serde(default = "default_voice_overlay_bottom_offset")]
    pub voiceOverlayBottomOffset: f64,

    // Keyboard shortcuts (replaces translateShortcut, replaceShortcut)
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
            primaryLanguage: "vi".to_string(),
            secondaryLanguage: "en".to_string(),
            translateShortcut: "Shift+Space".to_string(),
            replaceShortcut: "Ctrl+Shift+R".to_string(),
            useWin32Hotkeys: Some(false),
            win32TranslateShortcut: Some("F5".to_string()),
            win32ReplaceShortcut: Some("Shift+F5".to_string()),
            autoCloseSeconds: 0,
            rememberPosition: true,
            popupLeft: -1.0,
            popupTop: -1.0,
            popupWidth: 300.0,
            popupHeight: 100.0,
            pinned: true,
            locked: true,
            googleTranslateEndpoint: "https://translate.googleapis.com/translate_a/single"
                .to_string(),
            requestTimeoutMs: 30000,
            appVersion: "0.1.0".to_string(),
            autostart: true,
            voice: None,
            voiceOverlayBottomOffset: 50.0,
            bindings,
        }
    }
}

#[allow(dead_code)] // Helper accessors kept for future use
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
#[allow(dead_code)]
pub fn get_bindings(_app: &tauri::AppHandle) -> std::collections::HashMap<String, ShortcutBinding> {
    let settings = Settings::default();
    // Return default bindings for now - the actual settings are loaded via commands
    // In a full implementation, we'd read from the store here
    settings.bindings
}

/// Get a specific binding by ID
#[allow(dead_code)]
pub fn get_binding_by_id(_app: &tauri::AppHandle, id: &str) -> Option<ShortcutBinding> {
    let settings = Settings::default();
    settings.bindings.get(id).cloned()
}

/// Get default bindings
#[allow(dead_code)]
pub fn get_default_bindings() -> std::collections::HashMap<String, ShortcutBinding> {
    let settings = Settings::default();
    settings.bindings
}

/// Load full settings from app (helper for commands)
/// This is a placeholder - actual implementation reads from store
#[allow(dead_code)]
pub fn load_settings(app: &tauri::AppHandle) -> Settings {
    let _ = app;
    Settings::default()
}

/// Save settings to app (helper for commands)
/// This is a placeholder - actual implementation writes to store
#[allow(dead_code)]
pub fn save_settings_to_app(app: &tauri::AppHandle, settings: Settings) -> Result<(), String> {
    let _ = app;
    let _ = settings;
    // Actual save happens via commands::settings::save_settings
    Ok(())
}
