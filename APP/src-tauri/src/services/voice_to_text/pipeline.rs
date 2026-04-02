use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{mpsc, Arc, Mutex};

use futures_util::{SinkExt, StreamExt};
use tauri::{Emitter, Manager};
use tokio_tungstenite::tungstenite::Message;

use super::audio::{self, FrameResampler, TARGET_RATE};
use super::config::VoiceConfig;
use super::soniox;
use super::types::{AudioChunk, RecordingState, SonioxResponse, VoiceEvent};

// ─────────────────────────────────────────────────────────────
// SessionContext
// ─────────────────────────────────────────────────────────────
pub struct SessionContext {
    config: VoiceConfig,
    state: Arc<Mutex<RecordingState>>,
    stop_signal: Arc<AtomicBool>,
    app_handle: tauri::AppHandle,
}

// ─────────────────────────────────────────────────────────────
// VoicePipeline
// ─────────────────────────────────────────────────────────────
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

    pub fn get_config(&self) -> VoiceConfig {
        self.config.lock()
            .map(|g| g.clone())
            .unwrap_or_default()
    }

    pub fn update_config(&self, config: VoiceConfig) {
        if let Ok(mut guard) = self.config.lock() {
            *guard = config;
        }
    }

    pub fn get_state(&self) -> RecordingState {
        self.state.lock()
            .map(|g| g.clone())
            .unwrap_or(RecordingState::Idle)
    }

    pub fn prepare_session(&self) -> Result<SessionContext, String> {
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

        self.stop_signal.store(false, Ordering::Relaxed);

        *self.state.lock()
            .map_err(|e| format!("State lock poisoned: {}", e))? = RecordingState::Connecting;
        let _ = self.app_handle.emit("voice-event", &VoiceEvent::StateChanged {
            state: RecordingState::Connecting,
        });

        crate::services::voice_overlay::show_voice_overlay(&self.app_handle);

        Ok(SessionContext {
            config,
            state: self.state.clone(),
            stop_signal: self.stop_signal.clone(),
            app_handle: self.app_handle.clone(),
        })
    }

    pub fn stop_recording(&self) -> Result<(), String> {
        let state = self.state.lock()
            .map_err(|e| format!("State lock poisoned: {}", e))?;
        if !matches!(*state, RecordingState::Recording | RecordingState::Connecting) {
            return Err("Khong dang ghi am".to_string());
        }
        drop(state);

        log::info!("[voice] Stop recording...");
        self.stop_signal.store(true, Ordering::Relaxed);

        *self.state.lock()
            .map_err(|e| format!("State lock poisoned: {}", e))? = RecordingState::Processing;
        let _ = self.app_handle.emit("voice-event", &VoiceEvent::StateChanged {
            state: RecordingState::Processing,
        });
        Ok(())
    }
}

// ─────────────────────────────────────────────────────────────
// Helper: set state + emit
// ─────────────────────────────────────────────────────────────
fn set_state(state: &Arc<Mutex<RecordingState>>, app: &tauri::AppHandle, new_state: RecordingState) {
    if let Ok(mut guard) = state.lock() {
        *guard = new_state.clone();
    }
    let _ = app.emit("voice-event", &VoiceEvent::StateChanged { state: new_state.clone() });
    if let Some(overlay) = app.get_webview_window("voice_overlay") {
        let _ = overlay.emit("voice-event", &VoiceEvent::StateChanged { state: new_state.clone() });
    }
    if matches!(new_state, RecordingState::Idle) || matches!(new_state, RecordingState::Error(_)) {
        crate::services::voice_overlay::hide_voice_overlay(app);
    }
}

// ─────────────────────────────────────────────────────────────
// run_recording_session
// ─────────────────────────────────────────────────────────────
pub async fn run_recording_session(ctx: SessionContext) -> Result<(), String> {

    // ── Ket qua mic thread ──────────────────────────────────
    struct MicReady {
        sample_rx: mpsc::Receiver<AudioChunk>,
        rate: u32,
    }

    // ── Khoi dong WS connect + Mic open DONG THOI ───────────
    log::info!("[voice] Bat dau WS connect + Mic open song song...");

    // Channel de mic thread bao ket qua
    let (mic_tx, mic_rx) = mpsc::channel::<Result<MicReady, String>>();

    let selected_mic = ctx.config.selected_mic.clone();
    let stop_signal_for_mic = ctx.stop_signal.clone();

    // Channel de bao mic thread shutdown (drop stream dung cach)
    let (mic_shutdown_tx, mic_shutdown_rx) = mpsc::channel::<()>();

    // Mic thread (std::thread vi cpal khong Send)
    std::thread::spawn(move || {
        let device = match audio::get_device(selected_mic.as_deref()) {
            Ok(d) => d,
            Err(e) => { let _ = mic_tx.send(Err(e)); return; }
        };
        let stream_config = match audio::get_preferred_config(&device) {
            Ok(c) => c,
            Err(e) => { let _ = mic_tx.send(Err(e)); return; }
        };
        let rate = stream_config.sample_rate().0;
        let ch = stream_config.channels() as usize;
        let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();

        let stream = match audio::build_stream_dispatch(
            &device, &stream_config, sample_tx, ch, stop_signal_for_mic,
        ) {
            Ok(s) => s,
            Err(e) => { let _ = mic_tx.send(Err(e)); return; }
        };

        use cpal::traits::StreamTrait;
        if let Err(e) = stream.play() {
            let _ = mic_tx.send(Err(format!("Play stream failed: {}", e)));
            return;
        }

        // Bao session biet mic san sang (stream dang chay)
        let _ = mic_tx.send(Ok(MicReady { sample_rx, rate }));

        // Giu stream song cho den khi nhan lenh shutdown
        // Khi mic_shutdown_rx nhan tin hieu (hoac sender bi drop), stream duoc drop → mic tat that su
        let _ = mic_shutdown_rx.recv();
        drop(stream);
        log::info!("[voice] Mic stream da dong, mic tat");
    });

    // WS connect (async, chay song song voi mic thread o tren)
    log::info!("[voice] Connecting Soniox...");
    let ws_result = tokio_tungstenite::connect_async(soniox::SONIOX_WS).await;
    let (ws, _) = ws_result.map_err(|e| {
        let msg = format!("WebSocket connect failed: {}", e);
        log::error!("[voice] {}", msg);
        set_state(&ctx.state, &ctx.app_handle, RecordingState::Error(msg.clone()));
        msg
    })?;
    log::info!("[voice] Da ket noi Soniox");

    // Doi mic thread xong (thường mic xong truoc WS nen doi rat nhanh)
    let mic = mic_rx
        .recv_timeout(std::time::Duration::from_secs(5))
        .map_err(|_| "Mic thread timeout".to_string())?
        .map_err(|e| {
            set_state(&ctx.state, &ctx.app_handle, RecordingState::Error(e.clone()));
            e
        })?;
    log::info!("[voice] Mic san sang (rate={}Hz)", mic.rate);

    let (mut ws_write, mut ws_read) = ws.split();

    // ── Send config ─────────────────────────────────────────
    let config_json = soniox::make_soniox_config(&ctx.config);
    let translation_enabled = ctx.config.translation_enabled;
    ws_write.send(Message::Text(config_json)).await.map_err(|e| {
        let msg = format!("Gui config failed: {}", e);
        set_state(&ctx.state, &ctx.app_handle, RecordingState::Error(msg.clone()));
        msg
    })?;
    log::info!("[voice] Config sent (translation: {})", translation_enabled);

    // ── Set state Recording ──────────────────────────────────
    set_state(&ctx.state, &ctx.app_handle, RecordingState::Recording);
    log::info!("[voice] Dang ghi am...");

    // ── PCM channel ─────────────────────────────────────────
    let (pcm_tx, pcm_rx) = tokio::sync::mpsc::channel::<Vec<u8>>(100);
    let stop_signal = ctx.stop_signal.clone();
    let state_for_stream = ctx.state.clone();
    let app_for_stream = ctx.app_handle.clone();
    let sample_rx = mic.sample_rx;
    let rate = mic.rate;

    // ── Audio processing thread ──────────────────────────────
    std::thread::spawn(move || {
        let mut resampler = FrameResampler::new(rate as usize, TARGET_RATE as usize);
        loop {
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
                    if stop_signal.load(Ordering::Relaxed) {
                        std::thread::sleep(std::time::Duration::from_millis(300));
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
        log::info!("[voice] Stream thread ket thuc");
        drop(state_for_stream);
        drop(app_for_stream);
    });

    // ── Send task (PCM -> WS) ────────────────────────────────
    let mut pcm_rx = pcm_rx;
    let send_task = tokio::spawn(async move {
        while let Some(pcm) = pcm_rx.recv().await {
            if ws_write.send(Message::Binary(pcm)).await.is_err() {
                break;
            }
        }
        ws_write
    });

    // ── Recv task (WS -> transcript) ─────────────────────────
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
                        if t.text.trim() == "<end>" { continue; }
                        let status = t.translation_status.as_deref().unwrap_or("none");
                        match status {
                            "original" | "none" => {
                                if t.is_final { original_text.push_str(&t.text); }
                                else { nf_original.push_str(&t.text); }
                            }
                            "translation" => {
                                if t.is_final { translated_text.push_str(&t.text); }
                                else { nf_translated.push_str(&t.text); }
                            }
                            _ => {
                                if t.is_final { original_text.push_str(&t.text); }
                                else { nf_original.push_str(&t.text); }
                            }
                        }
                    }
                    let event = VoiceEvent::TranscriptUpdate {
                        original: format!("{}{}", original_text, nf_original),
                        translated: if translation_enabled {
                            Some(format!("{}{}", translated_text, nf_translated))
                        } else {
                            None
                        },
                        is_final: false,
                    };
                    let _ = app_for_recv.emit("voice-event", &event);
                    if let Some(overlay) = app_for_recv.get_webview_window("voice_overlay") {
                        let _ = overlay.emit("voice-event", &event);
                    }
                }
            }
        }
        (original_text, translated_text)
    });

    // ── Completion task ──────────────────────────────────────
    let state_for_finish = ctx.state.clone();
    let app_for_finish = ctx.app_handle.clone();
    let stop_for_finish = ctx.stop_signal.clone();

    tokio::spawn(async move {
        // mic_shutdown_tx duoc move vao day, khi task nay ket thuc → drop → mic tat
        loop {
            if stop_for_finish.load(Ordering::Relaxed) { break; }
            tokio::time::sleep(tokio::time::Duration::from_millis(50)).await;
        }

        // Gui empty frame + dong WS -> Soniox tra finished ngay, khong doi endpoint timeout
        if let Ok(mut ws_write) = send_task.await {
            let _ = ws_write.send(Message::Text(String::new())).await;
            let _ = ws_write.close().await;
        }

        // Tat mic that su: drop shutdown sender → mic thread drop stream → mic tat
        drop(mic_shutdown_tx);
        log::info!("[voice] Da gui tin hieu tat mic");

        let (original_text, translated_text) = recv_task.await
            .unwrap_or_else(|_| (String::new(), String::new()));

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

        let was_translated = !translated_text.trim().is_empty();
        let final_text = if was_translated { translated_text } else { original_text };

        let _ = app_for_finish.emit("voice-event", &VoiceEvent::Finished {
            final_text: final_text.clone(),
            was_translated,
        });
        set_state(&state_for_finish, &app_for_finish, RecordingState::Idle);
        crate::services::voice_overlay::hide_voice_overlay(&app_for_finish);
        log::info!("[voice] Session hoan thanh");
    });

    Ok(())
}

// ─────────────────────────────────────────────────────────────
// do_paste
// ─────────────────────────────────────────────────────────────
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
