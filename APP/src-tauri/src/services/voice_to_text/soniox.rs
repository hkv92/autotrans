use super::config::VoiceConfig;
use super::types::SonioxConfig;

pub const SONIOX_WS: &str = "wss://stt-rt.soniox.com/transcribe-websocket";

/// Tao Soniox config JSON tu VoiceConfig
pub fn make_soniox_config(config: &VoiceConfig) -> String {
    let translation = if config.translation_enabled {
        let mode = match config.translation_mode {
            super::config::TranslationMode::OneWay => "one_way",
            super::config::TranslationMode::TwoWay => "two_way",
        };
        Some(serde_json::json!({
            "type": mode,
            "target_language": config.target_language
        }))
    } else {
        None
    };

    // max_endpoint_delay_ms = 3000: cho Soniox du thoi gian xu ly endpoint
    // Viec ket thuc nhanh duoc xu ly bang ws_write.close() trong completion_task
    let max_endpoint_delay_ms = 3000;

    // Xu ly auto language detection
    let (enable_language_identification, language_hints) = if config.language == "auto" {
        // Auto: bat language identification, gui tat ca ngon ngu ho tro
        log::info!("[soniox] Auto language detection enabled");
        (
            true,
            vec![
                "vi".to_string(),
                "en".to_string(),
                "ja".to_string(),
                "ko".to_string(),
                "zh".to_string(),
                "fr".to_string(),
                "de".to_string(),
                "es".to_string(),
                "ru".to_string(),
                "th".to_string(),
            ],
        )
    } else {
        // Ngon ngu cu the: tat language identification, chi dung ngon ngu do
        log::info!("[soniox] Using specific language: {}", config.language);
        (false, vec![config.language.clone()])
    };

    log::info!(
        "[soniox] max_endpoint_delay_ms={} (hardcoded)",
        max_endpoint_delay_ms
    );

    serde_json::to_string(&SonioxConfig {
        api_key: config.soniox_api_key.clone(),
        model: "stt-rt-v4".to_string(),
        audio_format: "pcm_s16le".to_string(),
        sample_rate: super::audio::TARGET_RATE,
        num_channels: 1,
        language_hints,
        enable_endpoint_detection: true,
        enable_language_identification,
        translation,
        max_endpoint_delay_ms: Some(max_endpoint_delay_ms),
    })
    .unwrap()
}
