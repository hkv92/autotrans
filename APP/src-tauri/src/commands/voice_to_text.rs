use std::sync::Mutex;
use tauri::State;

use crate::services::voice_to_text::{MicDevice, VoiceConfig, VoicePipeline};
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

