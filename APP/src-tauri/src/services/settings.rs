use serde::{Deserialize, Serialize};
use std::collections::HashMap;

/// Id cac hanh dong co phim tat. Thu tu = thu tu dang ky luc khoi dong.
pub const ACTION_TRANSCRIBE: &str = "transcribe";
pub const ACTION_TRANSLATE: &str = "translate";
pub const ACTION_REPLACE: &str = "replace";
pub const ACTIONS: [&str; 3] = [ACTION_TRANSCRIBE, ACTION_TRANSLATE, ACTION_REPLACE];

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

    // Phim tat theo tung hanh dong (transcribe / translate / replace)
    #[serde(default)]
    pub bindings: HashMap<String, ShortcutBinding>,
}

impl Default for Settings {
    fn default() -> Self {
        let mut bindings = HashMap::new();

        // Voice hotkey (transcribe)
        bindings.insert(
            ACTION_TRANSCRIBE.to_string(),
            ShortcutBinding {
                id: ACTION_TRANSCRIBE.to_string(),
                name: "Voice Recording".to_string(),
                description: "Start/stop voice recording".to_string(),
                default_binding: "Ctrl+Space".to_string(),
                current_binding: "Ctrl+Space".to_string(),
            },
        );

        // Translate shortcut
        bindings.insert(
            ACTION_TRANSLATE.to_string(),
            ShortcutBinding {
                id: ACTION_TRANSLATE.to_string(),
                name: "Translate".to_string(),
                description: "Translate selected text".to_string(),
                default_binding: "Shift+Space".to_string(),
                current_binding: "Shift+Space".to_string(),
            },
        );

        // Replace shortcut
        bindings.insert(
            ACTION_REPLACE.to_string(),
            ShortcutBinding {
                id: ACTION_REPLACE.to_string(),
                name: "Replace".to_string(),
                description: "Replace selected text with translation".to_string(),
                default_binding: "Ctrl+Shift+R".to_string(),
                current_binding: "Ctrl+Shift+R".to_string(),
            },
        );


        Self {
            primaryLanguage: "vi".to_string(),
            secondaryLanguage: "en".to_string(),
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

/// Doc phim tat tu store: lay mac dinh, chi ghi de phim da luu cho cac hanh dong hop le.
/// Hanh dong thieu trong store (hoac id la) khong lam hong ket qua.
pub fn load_bindings(app: &tauri::AppHandle) -> std::collections::HashMap<String, ShortcutBinding> {
    use tauri_plugin_store::StoreExt;

    let mut bindings = Settings::default().bindings;
    let stored = app
        .store("settings.json")
        .ok()
        .and_then(|store| store.get("settings"))
        .and_then(|settings| settings.get("bindings").cloned());

    if let Some(serde_json::Value::Object(map)) = stored {
        for (id, value) in map {
            let Some(binding) = bindings.get_mut(&id) else { continue };
            let Ok(saved) = serde_json::from_value::<ShortcutBinding>(value) else { continue };
            if !saved.current_binding.trim().is_empty() {
                binding.current_binding = saved.current_binding;
            }
        }
    }

    resolve_duplicate_bindings(&mut bindings);
    bindings
}

/// Moi to hop phim chi dung cho mot hanh dong. Du lieu luu tu ban cu co the bi trung;
/// hanh dong dung sau (theo thu tu `ACTIONS`) duoc tra ve phim mac dinh.
fn resolve_duplicate_bindings(bindings: &mut std::collections::HashMap<String, ShortcutBinding>) {
    use crate::services::hotkey::parse_shortcut;

    let mut taken = Vec::new();
    for action in ACTIONS {
        let Some(binding) = bindings.get_mut(action) else { continue };
        let parsed = parse_shortcut(&binding.current_binding).ok();
        if let Some(shortcut) = parsed {
            if taken.contains(&shortcut) {
                log::debug!(
                    "[Settings] Phim '{}' cua '{}' bi trung, tra ve mac dinh '{}'",
                    binding.current_binding,
                    action,
                    binding.default_binding
                );
                binding.current_binding = binding.default_binding.clone();
                if let Ok(default_shortcut) = parse_shortcut(&binding.current_binding) {
                    taken.push(default_shortcut);
                }
                continue;
            }
            taken.push(shortcut);
        }
    }
}

/// Ghi phim tat vao store, giu nguyen cac truong settings khac.
pub fn save_bindings(
    app: &tauri::AppHandle,
    bindings: &std::collections::HashMap<String, ShortcutBinding>,
) -> Result<(), String> {
    use tauri_plugin_store::StoreExt;

    let store = app
        .store("settings.json")
        .map_err(|e| format!("Failed to access store: {}", e))?;

    let mut settings = store
        .get("settings")
        .and_then(|v| v.as_object().cloned())
        .unwrap_or_default();
    let value = serde_json::to_value(bindings)
        .map_err(|e| format!("Failed to serialize bindings: {}", e))?;
    settings.insert("bindings".to_string(), value);

    store.set("settings", serde_json::Value::Object(settings));
    store.save().map_err(|e| format!("Failed to save: {}", e))
}
