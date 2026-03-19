use crate::managers::audio::AudioRecordingManager;
use crate::managers::history::HistoryManager;
use crate::settings;
use log::{error, info};
use std::sync::Arc;
use std::thread;
use std::time::Duration;
use tauri::{AppHandle, Emitter, Manager};

/// Save Soniox transcription result to history.
#[tauri::command]
#[specta::specta]
pub async fn save_soniox_history(
    app: AppHandle,
    original_text: String,
    translated_text: Option<String>,
) -> Result<(), String> {
    info!("[SonioxCmd] save_soniox_history called: original_len={}, has_translation={}", original_text.len(), translated_text.is_some());

    let hm = app
        .try_state::<Arc<HistoryManager>>()
        .ok_or_else(|| {
            error!("[SonioxCmd] HistoryManager not initialized");
            "HistoryManager not initialized".to_string()
        })?;

    hm.save_cloud_transcription(original_text, translated_text)
        .map_err(|e| {
            error!("[SonioxCmd] save_cloud_transcription failed: {}", e);
            format!("Failed to save history: {}", e)
        })?;

    info!("[SonioxCmd] Saved Soniox history entry");
    Ok(())
}

/// Paste Soniox result text into the active application.
#[tauri::command]
#[specta::specta]
pub async fn paste_soniox_result(app: AppHandle, text: String) -> Result<(), String> {
    info!("[SonioxCmd] paste_soniox_result called: {} chars", text.len());

    // clipboard::paste() is sync and needs main thread access
    let app_clone = app.clone();
    app.run_on_main_thread(move || {
        info!("[SonioxCmd] paste executing on main thread");
        if let Err(e) = crate::utils::paste(text, app_clone) {
            error!("[SonioxCmd] Failed to paste Soniox result: {}", e);
        } else {
            info!("[SonioxCmd] Paste succeeded");
        }
    })
    .map_err(|e| {
        error!("[SonioxCmd] Failed to schedule paste on main thread: {}", e);
        format!("Failed to schedule paste on main thread: {}", e)
    })?;

    Ok(())
}

// ─── Soniox Settings Commands ────────────────────────────────────

#[tauri::command]
#[specta::specta]
pub fn change_soniox_api_key_setting(app: AppHandle, api_key: String) -> Result<(), String> {
    info!("[SonioxCmd] change_soniox_api_key_setting: key_len={}", api_key.len());
    let mut s = settings::get_settings(&app);
    s.soniox_api_key = api_key;
    settings::write_settings(&app, s);
    Ok(())
}

#[tauri::command]
#[specta::specta]
pub fn change_soniox_source_lang_setting(app: AppHandle, language: String) -> Result<(), String> {
    let mut s = settings::get_settings(&app);
    s.soniox_source_lang = language;
    settings::write_settings(&app, s);
    Ok(())
}

#[tauri::command]
#[specta::specta]
pub fn change_soniox_target_lang_setting(app: AppHandle, language: String) -> Result<(), String> {
    let mut s = settings::get_settings(&app);
    s.soniox_target_lang = language;
    settings::write_settings(&app, s);
    Ok(())
}

/// Test Soniox recording: records 5 seconds of audio and emits soniox-audio-ready event.
/// Frontend should listen to this event and send the audio to Soniox API.
#[tauri::command]
#[specta::specta]
pub async fn test_soniox_recording(app: AppHandle) -> Result<(), String> {
    info!("[SonioxCmd] test_soniox_recording called");

    // Emit soniox-start event for frontend to prepare
    let _ = app.emit("soniox-start", ());
    info!("[SonioxCmd] Emitted soniox-start event");

    let rm = app
        .try_state::<Arc<AudioRecordingManager>>()
        .ok_or_else(|| {
            error!("[SonioxCmd] AudioRecordingManager not initialized");
            "AudioRecordingManager not initialized".to_string()
        })?;

    // Start recording
    rm.try_start_recording("test_soniox")
        .map_err(|e| {
            error!("[SonioxCmd] Failed to start recording: {}", e);
            format!("Failed to start recording: {}", e)
        })?;

    info!("[SonioxCmd] Recording started, sleeping 5 seconds");

    // Record for 5 seconds
    thread::sleep(Duration::from_secs(5));

    // Stop recording and get samples
    let samples = rm.stop_recording("test_soniox");

    match samples {
        Some(samples) if !samples.is_empty() => {
            info!("[SonioxCmd] Got {} samples, converting to PCM s16le", samples.len());

            // Convert f32 → PCM s16le bytes
            let pcm_bytes: Vec<u8> = samples
                .iter()
                .flat_map(|&sample| {
                    let i16_val = (sample.clamp(-1.0, 1.0) * 32767.0) as i16;
                    i16_val.to_le_bytes()
                })
                .collect();

            info!("[SonioxCmd] PCM bytes: {}, emitting soniox-audio-ready", pcm_bytes.len());

            // Send PCM data to frontend
            app.emit("soniox-audio-ready", &pcm_bytes)
                .map_err(|e| {
                    error!("[SonioxCmd] Failed to emit soniox-audio-ready: {}", e);
                    format!("Failed to emit event: {}", e)
                })?;

            info!("[SonioxCmd] Test recording completed successfully");
            Ok(())
        }
        _ => {
            error!("[SonioxCmd] No samples retrieved");
            Err("No audio samples recorded".to_string())
        }
    }
}
