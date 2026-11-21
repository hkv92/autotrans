use serde::{Deserialize, Serialize};

/// Che do dich: mot chieu hoac hai chieu
#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
#[serde(rename_all = "snake_case")]
pub enum TranslationMode {
    OneWay,
    TwoWay,
}

/// Cau hinh Voice-to-Text
#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct VoiceConfig {
    /// Soniox API key
    pub soniox_api_key: String,

    /// Mic da chon (None = default device)
    pub selected_mic: Option<String>,

    /// Phim tat giu de ghi am
    #[serde(default = "default_hotkey")]
    pub hotkey: String,

    /// Ngon ngu chinh: "vi", "en", ...
    pub language: String,

    /// Bat/tat dich tu dong
    pub translation_enabled: bool,

    /// Che do dich
    pub translation_mode: TranslationMode,

    /// Ngon ngu dich den: "en", "vi", ...
    pub target_language: String,

    /// Che do nhan giu (push-to-talk): true = nhan giu, false = toggle
    #[serde(default)]
    pub push_to_talk: bool,
}

fn default_hotkey() -> String {
    "F6".to_string()
}

impl Default for VoiceConfig {
    fn default() -> Self {
        Self {
            soniox_api_key: String::new(),
            selected_mic: None,
            hotkey: default_hotkey(),
            language: "vi".to_string(),
            translation_enabled: true,
            translation_mode: TranslationMode::OneWay,
            target_language: "en".to_string(),
            push_to_talk: false, // Default to toggle mode (backward compatible)
        }
    }
}

