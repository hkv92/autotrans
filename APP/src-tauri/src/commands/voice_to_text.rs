use std::sync::Mutex;
use tauri::State;

use crate::services::voice_to_text::{MicDevice, VoiceConfig, VoicePipeline, RecordingState};
use crate::services::voice_to_text::pipeline::run_recording_session;

/// Bat dau ghi am (goi khi F6 Down)
#[tauri::command]
pub async fn start_voice_recording(
    pipeline: State<'_, Mutex<VoicePipeline>>,
) -> Result<(), String> {
    // Goi prepare_session (sync) roi drop lock truoc khi await
    let ctx = {
        let p = pipeline.lock().map_err(|e| e.to_string())?;
        p.prepare_session()?
        // Lock duoc drop tai day
    };

    // Gio co the await ma khong giu lock
    run_recording_session(ctx).await
}

/// Dung ghi am (goi khi F6 Up)
#[tauri::command]
pub fn stop_voice_recording(
    pipeline: State<'_, Mutex<VoicePipeline>>,
) -> Result<(), String> {
    let pipeline = pipeline.lock().map_err(|e| e.to_string())?;
    pipeline.stop_recording()
}

/// Toggle ghi am (toggle mode): Neu dang Idle → start, neu dang Recording → stop
/// Command nay duoc goi khi user nhan phim tat trong toggle mode
#[tauri::command]
pub async fn toggle_voice_recording(
    pipeline: State<'_, Mutex<VoicePipeline>>,
) -> Result<String, String> {
    // Check state hien tai
    let state = {
        let p = pipeline.lock().map_err(|e| e.to_string())?;
        p.get_state()
    };

    match state {
        RecordingState::Idle => {
            // Start recording
            log::info!("[voice] Toggle: Starting recording");
            start_voice_recording(pipeline).await?;
            Ok("started".to_string())
        }
        RecordingState::Recording => {
            // Stop recording
            log::info!("[voice] Toggle: Stopping recording");
            stop_voice_recording(pipeline)?;
            Ok("stopped".to_string())
        }
        RecordingState::Connecting | RecordingState::Processing => {
            // Ignore trong cac state trung gian
            log::info!("[voice] Toggle: Ignored (state: {:?})", state);
            Ok("ignored".to_string())
        }
        RecordingState::Error(_) => {
            // Reset tu error ve idle, sau do start
            log::info!("[voice] Toggle: Resetting from error, then starting");
            start_voice_recording(pipeline).await?;
            Ok("started".to_string())
        }
    }
}

/// Kiem tra API key Soniox co hoat dong khong (nut kiem tra trong Settings)
#[tauri::command]
pub async fn test_soniox_api_key(api_key: String) -> Result<(), String> {
    if api_key.trim().is_empty() {
        return Err("Vui lòng nhập API key".to_string());
    }
    crate::services::voice_to_text::soniox::test_api_key(&api_key).await
}

/// Lay danh sach mic devices
#[tauri::command]
pub fn get_mic_devices() -> Vec<MicDevice> {
    crate::services::voice_to_text::audio::list_devices()
}

/// Lay voice config hien tai
#[tauri::command]
pub fn get_voice_config(
    pipeline: State<'_, Mutex<VoicePipeline>>,
) -> Result<VoiceConfig, String> {
    let pipeline = pipeline.lock().map_err(|e| e.to_string())?;
    Ok(pipeline.get_config())
}

/// Cap nhat voice config
#[tauri::command]
pub fn save_voice_config(
    config: VoiceConfig,
    pipeline: State<'_, Mutex<VoicePipeline>>,
) -> Result<(), String> {
    let pipeline = pipeline.lock().map_err(|e| e.to_string())?;
    pipeline.update_config(config);
    log::info!("[voice] Config updated");
    Ok(())
}

