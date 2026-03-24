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
    pub hotkey: String,

    /// Ngon ngu chinh: "vi", "en", ...
    pub language: String,

    /// Bat/tat dich tu dong
    pub translation_enabled: bool,

    /// Che do dich
    pub translation_mode: TranslationMode,

    /// Ngon ngu dich den: "en", "vi", ...
    pub target_language: String,

    /// Thoi gian cho khoang nghi (giay) de coi la ket thuc cau - mac dinh 0.5s
    /// Range: 0.5 - 3.0 giay, step 0.5
    #[serde(default = "default_endpoint_delay_seconds")]
    pub endpoint_delay_seconds: f32,
}

fn default_endpoint_delay_seconds() -> f32 {
    0.5
}

impl Default for VoiceConfig {
    fn default() -> Self {
        Self {
            soniox_api_key: String::new(),
            selected_mic: None,
            hotkey: "F6".to_string(),
            language: "vi".to_string(),
            translation_enabled: true,
            translation_mode: TranslationMode::OneWay,
            target_language: "en".to_string(),
            endpoint_delay_seconds: 0.5,
        }
    }
}

