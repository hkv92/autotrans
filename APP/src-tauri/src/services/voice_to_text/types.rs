use serde::{Deserialize, Serialize};

/// Trang thai ghi am hien tai
#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum RecordingState {
    Idle,
    Connecting,
    Recording,
    Processing,
    Error(String),
}

/// Event gui toi frontend qua Tauri emit
#[derive(Debug, Clone, Serialize)]
#[serde(tag = "type")]
pub enum VoiceEvent {
    StateChanged { state: RecordingState },
    TranscriptUpdate {
        original: String,
        translated: Option<String>,
        is_final: bool,
    },
    Error { message: String },
    Finished {
        final_text: String,
        was_translated: bool,
    },
}

/// Internal: Audio chunk tu mic thread
pub enum AudioChunk {
    Samples(Vec<f32>),
    EndOfStream,
}

/// Thong tin mic device
#[derive(Debug, Clone, Serialize)]
pub struct MicDevice {
    pub name: String,
    pub is_default: bool,
}

/// Soniox WebSocket config (gui khi ket noi)
#[derive(Serialize)]
pub struct SonioxConfig {
    pub api_key: String,
    pub model: String,
    pub audio_format: String,
    pub sample_rate: u32,
    pub num_channels: u32,
    pub language_hints: Vec<String>,
    pub enable_endpoint_detection: bool,
    pub enable_language_identification: bool,
    #[serde(skip_serializing_if = "Option::is_none")]
    pub translation: Option<serde_json::Value>,
    #[serde(skip_serializing_if = "Option::is_none")]
    pub max_endpoint_delay_ms: Option<u32>,
}

/// Soniox WebSocket response
#[derive(Deserialize)]
pub struct SonioxResponse {
    #[serde(default)]
    pub tokens: Vec<SonioxToken>,
    #[serde(default)]
    pub finished: bool,
    #[serde(default)]
    pub error_code: Option<u32>,
    #[serde(default)]
    pub error_message: Option<String>,
}

/// Soniox token trong response
#[derive(Deserialize)]
pub struct SonioxToken {
    pub text: String,
    #[serde(default)]
    pub is_final: bool,
    #[serde(default)]
    pub translation_status: Option<String>,
}

