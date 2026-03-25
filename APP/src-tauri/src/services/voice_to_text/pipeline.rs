use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{mpsc, Arc, Mutex};

use futures_util::{SinkExt, StreamExt};
use tauri::{Emitter, Manager};
use tokio_tungstenite::tungstenite::Message;

use super::audio::{self, FrameResampler, TARGET_RATE};
use super::config::VoiceConfig;
use super::soniox;
use super::types::{AudioChunk, RecordingState, SonioxResponse, VoiceEvent};

/// Cau truc de truyen data cho recording session (tranh giu &self qua await)
pub struct SessionContext {
    config: VoiceConfig,
    state: Arc<Mutex<RecordingState>>,
    stop_signal: Arc<AtomicBool>,
    app_handle: tauri::AppHandle,
}

/// Main Voice-to-Text service, managed boi Tauri
pub struct VoicePipeline {
    config: Arc<Mutex<VoiceConfig>>,
    state: Arc<Mutex<RecordingState>>,
    stop_signal: Arc<AtomicBool>,
    app_handle: tauri::AppHandle,
}

impl VoicePipeline {
    pub fn new(app_handle: tauri::AppHandle) -> Self {
        Self {
            config: Arc::new(Mutex::new(VoiceConfig::default())),
            state: Arc::new(Mutex::new(RecordingState::Idle)),
            stop_signal: Arc::new(AtomicBool::new(false)),
            app_handle,
        }
    }

    /// Lay config hien tai
    pub fn get_config(&self) -> VoiceConfig {
        self.config.lock()
            .map(|guard| guard.clone())
            .unwrap_or_default()
    }

    /// Cap nhat config
    pub fn update_config(&self, config: VoiceConfig) {
        if let Ok(mut guard) = self.config.lock() {
            *guard = config;
        } else {
            log::error!("[voice] Config lock poisoned, cannot update");
        }
    }

    /// Lay state hien tai
    pub fn get_state(&self) -> RecordingState {
        self.state.lock()
            .map(|guard| guard.clone())
            .unwrap_or(RecordingState::Idle)
    }

    /// Chuan bi session context (SYNC - khong async, de command co the drop lock truoc await)
    /// Tra ve SessionContext neu san sang, hoac Err neu khong bat dau duoc
    pub fn prepare_session(&self) -> Result<SessionContext, String> {
        // Check khong dang ghi am
        {
            let state = self.state.lock()
                .map_err(|e| format!("State lock poisoned: {}", e))?;
            if matches!(*state, RecordingState::Recording | RecordingState::Connecting) {
                return Err("Dang ghi am roi".to_string());
            }
        }

        let config = self.get_config();
        if config.soniox_api_key.is_empty() {
            return Err("Chua cau hinh Soniox API key".to_string());
        }

        // Reset stop signal
        self.stop_signal.store(false, Ordering::Relaxed);

        // Set state Connecting
        *self.state.lock()
            .map_err(|e| format!("State lock poisoned: {}", e))? = RecordingState::Connecting;
        let _ = self.app_handle.emit("voice-event", &VoiceEvent::StateChanged {
            state: RecordingState::Connecting,
        });
        
        // Show overlay window
        crate::services::voice_overlay::show_voice_overlay(&self.app_handle);

        Ok(SessionContext {
            config,
            state: self.state.clone(),
            stop_signal: self.stop_signal.clone(),
            app_handle: self.app_handle.clone(),
        })
    }

    /// Dung ghi am (goi khi F6 Up)
    pub fn stop_recording(&self) -> Result<(), String> {
        let state = self.state.lock()
            .map_err(|e| format!("State lock poisoned: {}", e))?;
        if !matches!(*state, RecordingState::Recording | RecordingState::Connecting) {
            return Err("Khong dang ghi am".to_string());
        }
        drop(state);

        log::info!("[voice] Stop recording...");
        self.stop_signal.store(true, Ordering::Relaxed);

        // Set Processing state
        *self.state.lock()
            .map_err(|e| format!("State lock poisoned: {}", e))? = RecordingState::Processing;
        let _ = self.app_handle.emit("voice-event", &VoiceEvent::StateChanged {
            state: RecordingState::Processing,
        });
        Ok(())
    }
}

/// Helper: set state va emit event
fn set_state(state: &Arc<Mutex<RecordingState>>, app: &tauri::AppHandle, new_state: RecordingState) {
    if let Ok(mut guard) = state.lock() {
        *guard = new_state.clone();
    } else {
        log::error!("[voice] State lock poisoned, cannot set state");
        return;
    }
    
    // Emit toi tat ca windows
    let _ = app.emit("voice-event", &VoiceEvent::StateChanged { state: new_state.clone() });
    
    // Emit rieng cho overlay window (dam bao overlay nhan duoc)
    if let Some(overlay) = app.get_webview_window("voice_overlay") {
        let _ = overlay.emit("voice-event", &VoiceEvent::StateChanged { state: new_state.clone() });
    }
    
    // Hide overlay khi ve idle hoac error
    if matches!(new_state, RecordingState::Idle) || matches!(new_state, RecordingState::Error(_)) {
        crate::services::voice_overlay::hide_voice_overlay(app);
    }
}

/// Bat dau ghi am session (async, standalone - khong can &self)
/// Goi tu command SAU KHI da prepare_session() va drop lock
pub async fn run_recording_session(ctx: SessionContext) -> Result<(), String> {
    log::info!("[voice] Ket noi Soniox...");

    // 1. Connect Soniox WebSocket
    let ws_result = tokio_tungstenite::connect_async(soniox::SONIOX_WS).await;
    let (ws, _) = ws_result.map_err(|e| {
        let msg = format!("WebSocket connect failed: {}", e);
        log::error!("[voice] {}", msg);
        set_state(&ctx.state, &ctx.app_handle, RecordingState::Error(msg.clone()));
        msg
    })?;
    let (mut ws_write, mut ws_read) = ws.split();
    log::info!("[voice] Da ket noi Soniox");

    // 2. Send config ngay (truoc khi tao stream)
    let config_json = soniox::make_soniox_config(&ctx.config);
    let translation_enabled = ctx.config.translation_enabled;
    ws_write
        .send(Message::Text(config_json))
        .await
        .map_err(|e| {
            let msg = format!("Gui config failed: {}", e);
            log::error!("[voice] {}", msg);
            set_state(&ctx.state, &ctx.app_handle, RecordingState::Error(msg.clone()));
            msg
        })?;
    log::info!("[voice] Config sent (translation: {})", translation_enabled);

    // 3. Lay thong tin audio device (can cho stream thread)
    let selected_mic = ctx.config.selected_mic.clone();
    let stop_signal = ctx.stop_signal.clone();
    let state_for_stream = ctx.state.clone();
    let app_for_stream = ctx.app_handle.clone();

    // 4. Tao channel de stream thread gui PCM samples
    let (pcm_tx, pcm_rx) = tokio::sync::mpsc::channel::<Vec<u8>>(100);

    // 5. Stream thread: tao stream, play, resample, gui PCM, doi stop, drop stream
    // CRITICAL: cpal::Stream khong Send, phai tao VA drop trong cung 1 thread
    let (stream_ready_tx, stream_ready_rx) = std::sync::mpsc::channel::<Result<u32, String>>();

    std::thread::spawn(move || {
        // 5a. Tao stream trong thread nay (khong move stream qua thread boundary)
        let device = match audio::get_device(selected_mic.as_deref()) {
            Ok(d) => d,
            Err(e) => {
                let _ = stream_ready_tx.send(Err(e));
                return;
            }
        };
        let stream_config = match audio::get_preferred_config(&device) {
            Ok(c) => c,
            Err(e) => {
                let _ = stream_ready_tx.send(Err(e));
                return;
            }
        };
        let rate = stream_config.sample_rate().0;
        let ch = stream_config.channels() as usize;

        let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();

        let stream = match audio::build_stream_dispatch(
            &device, &stream_config, sample_tx, ch, stop_signal.clone(),
        ) {
            Ok(s) => s,
            Err(e) => {
                let _ = stream_ready_tx.send(Err(e));
                return;
            }
        };

        // 5b. Play stream
        use cpal::traits::StreamTrait;
        if let Err(e) = stream.play() {
            let _ = stream_ready_tx.send(Err(format!("Play stream failed: {}", e)));
            return;
        }

        // Bao async code biet stream da san sang
        let _ = stream_ready_tx.send(Ok(rate));

        // 5c. Set state Recording
        set_state(&state_for_stream, &app_for_stream, RecordingState::Recording);
        log::info!("[voice] Dang ghi am...");

        // 5d. Resample + convert PCM trong thread nay
        let mut resampler = FrameResampler::new(rate as usize, TARGET_RATE as usize);
        loop {
            // Check stop signal moi 10ms
            match sample_rx.recv_timeout(std::time::Duration::from_millis(10)) {
                Ok(AudioChunk::Samples(data)) => {
                    resampler.push(&data, |out| {
                        let _ = pcm_tx.blocking_send(audio::f32_to_pcm_s16le(out));
                    });
                }
                Ok(AudioChunk::EndOfStream) => {
                    resampler.finish(|out| {
                        let _ = pcm_tx.blocking_send(audio::f32_to_pcm_s16le(out));
                    });
                    break;
                }
                Err(std::sync::mpsc::RecvTimeoutError::Timeout) => {
                    // Check stop signal
                    if stop_signal.load(Ordering::Relaxed) {
                        // Doi 300ms de mic flush
                        std::thread::sleep(std::time::Duration::from_millis(300));
                        // Flush remaining samples
                        while let Ok(chunk) = sample_rx.try_recv() {
                            if let AudioChunk::Samples(data) = chunk {
                                resampler.push(&data, |out| {
                                    let _ = pcm_tx.blocking_send(audio::f32_to_pcm_s16le(out));
                                });
                            }
                        }
                        resampler.finish(|out| {
                            let _ = pcm_tx.blocking_send(audio::f32_to_pcm_s16le(out));
                        });
                        break;
                    }
                }
                Err(std::sync::mpsc::RecvTimeoutError::Disconnected) => {
                    resampler.finish(|out| {
                        let _ = pcm_tx.blocking_send(audio::f32_to_pcm_s16le(out));
                    });
                    break;
                }
            }
        }

        // 5e. Drop stream (ket thuc audio capture)
        drop(stream);
        log::info!("[voice] Stream thread ket thuc");
    });

    // 6. Doi stream thread san sang
    let _rate = stream_ready_rx.recv().map_err(|_| "Stream thread failed".to_string())??;

    // 7. Spawn send task (PCM -> WS)
    let mut pcm_rx = pcm_rx;
    let send_task = tokio::spawn(async move {
        while let Some(pcm) = pcm_rx.recv().await {
            if ws_write.send(Message::Binary(pcm)).await.is_err() {
                break;
            }
        }
        // Tra lai ws_write de gui empty frame sau
        ws_write
    });

    // 8. Spawn recv task (WS -> transcript)
    let app_for_recv = ctx.app_handle.clone();
    let recv_task = tokio::spawn(async move {
        let mut original_text = String::new();
        let mut translated_text = String::new();
        let mut nf_original = String::new();
        let mut nf_translated = String::new();

        while let Some(Ok(Message::Text(text))) = ws_read.next().await {
            if let Ok(resp) = serde_json::from_str::<SonioxResponse>(&text) {
                if let Some(code) = resp.error_code {
                    let msg = format!(
                        "Soniox error {}: {}",
                        code,
                        resp.error_message.as_deref().unwrap_or("?")
                    );
                    log::error!("[voice] {}", msg);
                    
                    let event = VoiceEvent::Error { message: msg };
                    let _ = app_for_recv.emit("voice-event", &event);
                    
                    // Emit rieng cho overlay window
                    if let Some(overlay) = app_for_recv.get_webview_window("voice_overlay") {
                        let _ = overlay.emit("voice-event", &event);
                    }
                    
                    break;
                }
                if resp.finished {
                    break;
                }
                if !resp.tokens.is_empty() {
                    nf_original.clear();
                    nf_translated.clear();

                    for t in &resp.tokens {
                        // Bỏ qua token <end> từ Soniox API
                        if t.text.trim() == "<end>" {
                            continue;
                        }

                        let status = t.translation_status.as_deref().unwrap_or("none");
                        match status {
                            "original" | "none" => {
                                if t.is_final {
                                    original_text.push_str(&t.text);
                                } else {
                                    nf_original.push_str(&t.text);
                                }
                            }
                            "translation" => {
                                if t.is_final {
                                    translated_text.push_str(&t.text);
                                } else {
                                    nf_translated.push_str(&t.text);
                                }
                            }
                            _ => {
                                if t.is_final {
                                    original_text.push_str(&t.text);
                                } else {
                                    nf_original.push_str(&t.text);
                                }
                            }
                        }
                    }

                    // Emit realtime transcript
                    let event = VoiceEvent::TranscriptUpdate {
                        original: format!("{}{}", original_text, nf_original),
                        translated: if translation_enabled {
                            Some(format!("{}{}", translated_text, nf_translated))
                        } else {
                            None
                        },
                        is_final: false,
                    };
                    
                    // Emit toi tat ca windows
                    let _ = app_for_recv.emit("voice-event", &event);
                    
                    // Emit rieng cho overlay window
                    if let Some(overlay) = app_for_recv.get_webview_window("voice_overlay") {
                        let _ = overlay.emit("voice-event", &event);
                    }
                }
            }
        }
        (original_text, translated_text)
    });

    // 9. Spawn completion task (doi stop -> finish session -> paste)
    let state_for_finish = ctx.state.clone();
    let app_for_finish = ctx.app_handle.clone();
    let stop_for_finish = ctx.stop_signal.clone();

    tokio::spawn(async move {
        // Doi stop signal (user tha F6)
        loop {
            if stop_for_finish.load(Ordering::Relaxed) {
                break;
            }
            tokio::time::sleep(tokio::time::Duration::from_millis(50)).await;
        }

        // Doi send task xong (stream thread da stop va flush PCM)
        // Gui empty frame de signal end-of-audio cho Soniox
        if let Ok(mut ws_write) = send_task.await {
            let _ = ws_write.send(Message::Text(String::new())).await;
        }

        // Doi recv task xong
        let (original_text, translated_text) = recv_task.await
            .unwrap_or_else(|_| (String::new(), String::new()));

        // Paste text
        let paste_text = if !translated_text.trim().is_empty() {
            translated_text.clone()
        } else if !original_text.trim().is_empty() {
            original_text.clone()
        } else {
            log::info!("[voice] Khong co text de paste");
            set_state(&state_for_finish, &app_for_finish, RecordingState::Idle);
            return;
        };

        log::info!("[voice] Paste: \"{}\"", paste_text);
        if let Err(e) = do_paste(&paste_text) {
            log::error!("[voice] Paste failed: {}", e);
        }

        // Finished
        let was_translated = !translated_text.trim().is_empty();
        let final_text = if was_translated {
            translated_text
        } else {
            original_text
        };

        let _ = app_for_finish.emit("voice-event", &VoiceEvent::Finished {
            final_text: final_text.clone(),
            was_translated,
        });
        set_state(&state_for_finish, &app_for_finish, RecordingState::Idle);
        
        // Hide overlay window
        crate::services::voice_overlay::hide_voice_overlay(&app_for_finish);
        
        log::info!("[voice] Session hoan thanh");
    });

    Ok(())
}

/// Paste text vao clipboard + Ctrl+V
fn do_paste(text: &str) -> Result<(), String> {
    use arboard::Clipboard;
    use enigo::{Direction, Enigo, Key, Keyboard, Settings};

    let mut clip = Clipboard::new().map_err(|e| format!("Clipboard init: {}", e))?;
    clip.set_text(text).map_err(|e| format!("Clipboard set: {}", e))?;

    std::thread::sleep(std::time::Duration::from_millis(100));

    let mut enigo = Enigo::new(&Settings::default())
        .map_err(|e| format!("Enigo init: {}", e))?;

    enigo.key(Key::Control, Direction::Press)
        .map_err(|e| format!("Press Ctrl: {}", e))?;
    std::thread::sleep(std::time::Duration::from_millis(50));

    enigo.key(Key::Unicode('v'), Direction::Click)
        .map_err(|e| format!("Click V: {}", e))?;
    std::thread::sleep(std::time::Duration::from_millis(50));

    enigo.key(Key::Control, Direction::Release)
        .map_err(|e| format!("Release Ctrl: {}", e))?;
    std::thread::sleep(std::time::Duration::from_millis(50));

    log::info!("[voice] Ctrl+V sent");
    Ok(())
}

