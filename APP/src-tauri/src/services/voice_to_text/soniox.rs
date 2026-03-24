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

    // Hardcode max_endpoint_delay_ms = 500 (0.5s - fastest response)
    let max_endpoint_delay_ms = 500;

    log::info!("[soniox] max_endpoint_delay_ms={} (hardcoded)", max_endpoint_delay_ms);

    serde_json::to_string(&SonioxConfig {
        api_key: config.soniox_api_key.clone(),
        model: "stt-rt-v4".to_string(),
        audio_format: "pcm_s16le".to_string(),
        sample_rate: super::audio::TARGET_RATE,
        num_channels: 1,
        language_hints: vec![config.language.clone()],
        enable_endpoint_detection: true,
        enable_language_identification: config.translation_enabled,
        translation,
        max_endpoint_delay_ms: Some(max_endpoint_delay_ms),
    })
    .unwrap()
}

