use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{mpsc, Arc, Mutex};

use futures_util::{SinkExt, StreamExt};
use tauri::{Emitter, Manager};
use tokio_tungstenite::tungstenite::Message;
use tokio_tungstenite::WebSocketStream;
use tokio::net::TcpStream;

use super::audio::{self, FrameResampler, TARGET_RATE};
use super::config::VoiceConfig;
use super::soniox;
use super::types::{AudioChunk, RecordingState, SonioxResponse, VoiceEvent};

// ─────────────────────────────────────────────────────────────
// Type alias
// ─────────────────────────────────────────────────────────────
type WsStream = WebSocketStream<tokio_tungstenite::MaybeTlsStream<TcpStream>>;
type WsPool = Arc<Mutex<Option<WsStream>>>;

// ─────────────────────────────────────────────────────────────
// SessionContext
// ─────────────────────────────────────────────────────────────
/// Cau truc de truyen data cho recording session (tranh giu &self qua await)
pub struct SessionContext {
    config: VoiceConfig,
    state: Arc<Mutex<RecordingState>>,
    stop_signal: Arc<AtomicBool>,
    app_handle: tauri::AppHandle,
    /// WS da connect san (lay tu pool), None neu pool trong
    ws: Option<WsStream>,
    /// Warm mic stream da mo san (None = chua co / dang build)
    warm_stream: Option<WarmMicStream>,
}

// ─────────────────────────────────────────────────────────────
// WarmMicStream: giu cpal stream song giua cac session
// Cpal::Stream khong Send, nen stream duoc giu trong 1 thread rieng.
// Gui stop_tx.send(()) de dong mic va giai phong thread.
// ─────────────────────────────────────────────────────────────
pub struct WarmMicStream {
    pub sample_rx: mpsc::Receiver<AudioChunk>,
    pub rate: u32,
    pub channels: usize,
    /// Gui () vao day de dong warm stream (drop stream trong thread cua no)
    pub stop_tx: std::sync::mpsc::SyncSender<()>,
}

impl Drop for WarmMicStream {
    fn drop(&mut self) {
        // Bao thread giu stream tu dong dong lai
        let _ = self.stop_tx.send(());
    }
}

// ─────────────────────────────────────────────────────────────
// VoicePipeline
// ─────────────────────────────────────────────────────────────
/// Main Voice-to-Text service, managed boi Tauri
pub struct VoicePipeline {
    config: Arc<Mutex<VoiceConfig>>,
    state: Arc<Mutex<RecordingState>>,
    stop_signal: Arc<AtomicBool>,
    app_handle: tauri::AppHandle,
    /// Pool giu WS da connect san (pre-connect)
    ws_pool: WsPool,
    /// Warm mic stream giu giua cac session
    warm_mic: Arc<Mutex<Option<WarmMicStream>>>,
}

impl VoicePipeline {
    pub fn new(app_handle: tauri::AppHandle) -> Self {
        Self {
            config: Arc::new(Mutex::new(VoiceConfig::default())),
            state: Arc::new(Mutex::new(RecordingState::Idle)),
            stop_signal: Arc::new(AtomicBool::new(false)),
            app_handle,
            ws_pool: Arc::new(Mutex::new(None)),
            warm_mic: Arc::new(Mutex::new(None)),
        }
    }

    /// Lay config hien tai
    pub fn get_config(&self) -> VoiceConfig {
        self.config.lock()
            .map(|guard| guard.clone())
            .unwrap_or_default()
    }

    /// Cap nhat config va re-trigger pre-connect neu api key thay doi
    pub fn update_config(&self, config: VoiceConfig) {
        let old_key = self.get_config().soniox_api_key.clone();
        let new_key = config.soniox_api_key.clone();

        if let Ok(mut guard) = self.config.lock() {
            *guard = config;
        } else {
            log::error!("[voice] Config lock poisoned, cannot update");
            return;
        }

        // Neu API key moi co gia tri va khac cu -> pre-connect ngay
        if !new_key.is_empty() && new_key != old_key {
            log::info!("[voice] API key changed, triggering pre-connect");
            self.trigger_preconnect();
        }
    }

    /// Lay state hien tai
    pub fn get_state(&self) -> RecordingState {
        self.state.lock()
            .map(|guard| guard.clone())
            .unwrap_or(RecordingState::Idle)
    }

    /// Spawn background task: connect WS va luu vao pool
    /// Goi sau: (1) app start co API key, (2) config update co key moi, (3) sau moi session ket thuc
    pub fn trigger_preconnect(&self) {
        let config = self.get_config();
        if config.soniox_api_key.is_empty() {
            return;
        }

        let pool = self.ws_pool.clone();

        // Kiem tra pool da co WS chua (tranh pre-connect trung)
        {
            let guard = pool.lock().unwrap_or_else(|e| e.into_inner());
            if guard.is_some() {
                log::info!("[voice] Pre-connect skip: pool da co WS san sang");
                return;
            }
        }

        log::info!("[voice] Pre-connect: bat dau ket noi Soniox...");
        tauri::async_runtime::spawn(async move {
            match tokio_tungstenite::connect_async(soniox::SONIOX_WS).await {
                Ok((ws, _)) => {
                    log::info!("[voice] Pre-connect: WS san sang, luu vao pool");
                    let mut guard = pool.lock().unwrap_or_else(|e| e.into_inner());
                    *guard = Some(ws);
                }
                Err(e) => {
                    log::warn!("[voice] Pre-connect that bai: {} (se thu lai khi user nhan hotkey)", e);
                }
            }
        });
    }

    /// Warm mic: mo stream ngay khi app start / sau session, giu song
    pub fn trigger_warm_mic(&self) {
        let config = self.get_config();
        let warm_mic = self.warm_mic.clone();

        // Kiem tra da co warm stream chua
        {
            let guard = warm_mic.lock().unwrap_or_else(|e| e.into_inner());
            if guard.is_some() {
                return;
            }
        }

        let selected_mic = config.selected_mic.clone();
        log::info!("[voice] Warm mic: mo stream san...");

        // Phai chay trong std::thread vi cpal khong Send
        std::thread::spawn(move || {
            match build_warm_mic_stream(selected_mic.as_deref()) {
                Ok(warm) => {
                    log::info!("[voice] Warm mic san sang (rate={}Hz, ch={})", warm.rate, warm.channels);
                    let mut guard = warm_mic.lock().unwrap_or_else(|e| e.into_inner());
                    *guard = Some(warm);
                }
                Err(e) => {
                    log::warn!("[voice] Warm mic that bai: {} (se mo khi record)", e);
                }
            }
        });
    }

    /// Chuan bi session context (SYNC - khong async)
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

        // Lay WS tu pool (neu co)
        let ws = {
            let mut guard = self.ws_pool.lock().unwrap_or_else(|e| e.into_inner());
            guard.take() // lay ra, pool thanh None
        };
        if ws.is_some() {
            log::info!("[voice] Lay WS tu pool (pre-connected) - khong can doi ket noi");
        } else {
            log::info!("[voice] Pool trong, se connect WS trong session");
        }

        // Lay warm mic stream (neu co)
        let warm_stream = {
            let mut guard = self.warm_mic.lock().unwrap_or_else(|e| e.into_inner());
            guard.take()
        };
        if warm_stream.is_some() {
            log::info!("[voice] Lay warm mic stream tu pool");
        } else {
            log::info!("[voice] Warm mic chua co, se mo trong session");
        }

        Ok(SessionContext {
            config,
            state: self.state.clone(),
            stop_signal: self.stop_signal.clone(),
            app_handle: self.app_handle.clone(),
            ws,
            warm_stream,
        })
    }

    /// Dung ghi am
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
// Helper: set state va emit event
// ─────────────────────────────────────────────────────────────
fn set_state(state: &Arc<Mutex<RecordingState>>, app: &tauri::AppHandle, new_state: RecordingState) {
    if let Ok(mut guard) = state.lock() {
        *guard = new_state.clone();
    } else {
        log::error!("[voice] State lock poisoned");
        return;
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
// Helper: build warm mic stream
// Stream (khong Send) duoc giu trong 1 std::thread rieng.
// Gui stop_tx de thread do tu dong drop stream va thoat.
// ─────────────────────────────────────────────────────────────
fn build_warm_mic_stream(selected_mic: Option<&str>) -> Result<WarmMicStream, String> {
    let device = audio::get_device(selected_mic)?;
    let stream_config = audio::get_preferred_config(&device)?;
    let rate = stream_config.sample_rate().0;
    let ch = stream_config.channels() as usize;

    let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();
    let stop_dummy = Arc::new(AtomicBool::new(false));

    let stream = audio::build_stream_dispatch(
        &device, &stream_config, sample_tx, ch, stop_dummy,
    )?;

    use cpal::traits::StreamTrait;
    stream.play().map_err(|e| format!("Play warm stream failed: {}", e))?;

    // Channel de bao thread giu stream dong lai
    let (stop_tx, stop_rx) = std::sync::mpsc::sync_channel::<()>(1);

    // Wrap stream trong SendWrapper de co the move vao thread
    // An toan vi: stream duoc tao va drop trong cung 1 thread nay
    struct SendStream(cpal::Stream);
    // SAFETY: cpal Stream tren Windows (WASAPI) an toan khi giu trong 1 thread
    // Chung ta chi move no vao thread de giu song, khong goi methods tu nhieu thread
    unsafe impl Send for SendStream {}

    let send_stream = SendStream(stream);

    // Thread nay chi giu stream song, doi stop signal roi drop
    std::thread::spawn(move || {
        let _stream = send_stream; // giu stream song
        let _ = stop_rx.recv(); // block cho den khi nhan stop
        // _stream duoc drop tai day -> mic dong
        log::info!("[voice] Warm mic stream thread ket thuc");
    });

    Ok(WarmMicStream {
        sample_rx,
        rate,
        channels: ch,
        stop_tx,
    })
}

// ─────────────────────────────────────────────────────────────
// run_recording_session
// ─────────────────────────────────────────────────────────────
/// Bat dau ghi am session (async, standalone)
pub async fn run_recording_session(ctx: SessionContext) -> Result<(), String> {

    // 1. Lay WS: tu pool (instant) hoac connect moi (co delay)
    let (mut ws_write, mut ws_read) = {
        let ws = match ctx.ws {
            Some(ws) => {
                log::info!("[voice] Su dung WS tu pool");
                ws
            }
            None => {
                log::info!("[voice] Pool trong, connecting Soniox...");
                let ws_result = tokio_tungstenite::connect_async(soniox::SONIOX_WS).await;
                let (ws, _) = ws_result.map_err(|e| {
                    let msg = format!("WebSocket connect failed: {}", e);
                    log::error!("[voice] {}", msg);
                    set_state(&ctx.state, &ctx.app_handle, RecordingState::Error(msg.clone()));
                    msg
                })?;
                log::info!("[voice] Da ket noi Soniox (fallback)");
                ws
            }
        };
        ws.split()
    };

    // 2. Send config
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

    // 3. Thong tin stream
    let selected_mic = ctx.config.selected_mic.clone();
    let stop_signal = ctx.stop_signal.clone();
    let state_for_stream = ctx.state.clone();
    let app_for_stream = ctx.app_handle.clone();

    // 4. Channel PCM
    let (pcm_tx, pcm_rx) = tokio::sync::mpsc::channel::<Vec<u8>>(100);
    let (stream_ready_tx, stream_ready_rx) = std::sync::mpsc::channel::<Result<u32, String>>();

    // 5. Stream thread: dung warm mic neu co, neu khong tao moi
    let warm_stream = ctx.warm_stream;

    std::thread::spawn(move || {
        // --- Lay hoac tao mic stream ---
        let (sample_rx, rate, ch) = match warm_stream {
            Some(mut warm) => {
                log::info!("[voice] Dung warm mic stream (0ms delay)");
                // Drain stale samples tich luy trong luc idle
                let mut drained = 0usize;
                while warm.sample_rx.try_recv().is_ok() {
                    drained += 1;
                }
                if drained > 0 {
                    log::info!("[voice] Drain {} stale sample chunks tu warm mic", drained);
                }
                // Lay ra fields, bao stream thread dong lai qua Drop
                let rate = warm.rate;
                let ch = warm.channels;
                // Huy bo Drop de giu stream song (stream thread se tiep tuc chay)
                // sample_rx se duoc dung boi recording thread nay
                let sample_rx = std::mem::replace(
                    &mut warm.sample_rx,
                    // dummy receiver (se bi drop ngay)
                    mpsc::channel::<AudioChunk>().1,
                );
                // Giu stop_tx cua warm stream: stop_tx.send(()) se dong stream
                // nhung ta KHONG muon dong stream ngay - ta muon tiep tuc dung no
                // => leak warm de khong trigger Drop
                std::mem::forget(warm);
                (sample_rx, rate, ch)
            }
            None => {
                log::info!("[voice] Mo mic moi (cold)");
                let device = match audio::get_device(selected_mic.as_deref()) {
                    Ok(d) => d,
                    Err(e) => { let _ = stream_ready_tx.send(Err(e)); return; }
                };
                let stream_config = match audio::get_preferred_config(&device) {
                    Ok(c) => c,
                    Err(e) => { let _ = stream_ready_tx.send(Err(e)); return; }
                };
                let rate = stream_config.sample_rate().0;
                let ch = stream_config.channels() as usize;
                let (sample_tx, sample_rx) = mpsc::channel::<AudioChunk>();
                let stream = match audio::build_stream_dispatch(
                    &device, &stream_config, sample_tx, ch, stop_signal.clone(),
                ) {
                    Ok(s) => s,
                    Err(e) => { let _ = stream_ready_tx.send(Err(e)); return; }
                };
                use cpal::traits::StreamTrait;
                if let Err(e) = stream.play() {
                    let _ = stream_ready_tx.send(Err(format!("Play stream failed: {}", e)));
                    return;
                }
                // Leak stream (song suot thread)
                std::mem::forget(stream);
                (sample_rx, rate, ch)
            }
        };

        // Bao async biet stream san sang
        let _ = stream_ready_tx.send(Ok(rate));

        // Set state Recording
        set_state(&state_for_stream, &app_for_stream, RecordingState::Recording);
        log::info!("[voice] Dang ghi am...");

        // Resample + convert PCM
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
    });

    // 6. Doi stream thread san sang
    let _rate = stream_ready_rx.recv().map_err(|_| "Stream thread failed".to_string())??;

    // 7. Send task (PCM -> WS)
    let mut pcm_rx = pcm_rx;
    let send_task = tokio::spawn(async move {
        while let Some(pcm) = pcm_rx.recv().await {
            if ws_write.send(Message::Binary(pcm)).await.is_err() {
                break;
            }
        }
        ws_write
    });

    // 8. Recv task (WS -> transcript)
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
                        if t.text.trim() == "<end>" {
                            continue;
                        }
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

    // 9. Completion task
    let state_for_finish = ctx.state.clone();
    let app_for_finish = ctx.app_handle.clone();
    let stop_for_finish = ctx.stop_signal.clone();

    // Clone pipeline handles de trigger pre-connect + warm mic sau session
    let app_for_refill = ctx.app_handle.clone();

    tokio::spawn(async move {
        // Doi stop signal
        loop {
            if stop_for_finish.load(Ordering::Relaxed) { break; }
            tokio::time::sleep(tokio::time::Duration::from_millis(50)).await;
        }

        // Doi send task, gui empty frame bao Soniox ket thuc audio
        // (empty Text frame = ky hieu Soniox nhan biet het audio, server xu ly phan con lai va tra finished ngay)
        if let Ok(mut ws_write) = send_task.await {
            let _ = ws_write.send(Message::Text(String::new())).await;
            // Dong WS write sau khi gui empty frame
            // Soniox se nhan end-of-stream va tra finished ma khong doi max_endpoint_delay
            let _ = ws_write.close().await;
        }

        // Doi recv task
        let (original_text, translated_text) = recv_task.await
            .unwrap_or_else(|_| (String::new(), String::new()));

        // Paste
        let paste_text = if !translated_text.trim().is_empty() {
            translated_text.clone()
        } else if !original_text.trim().is_empty() {
            original_text.clone()
        } else {
            log::info!("[voice] Khong co text de paste");
            set_state(&state_for_finish, &app_for_finish, RecordingState::Idle);
            // Re-fill pool sau session (du co text hay khong)
            refill_pool_and_warm_mic(&app_for_refill);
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

        // Re-fill pool + warm mic cho session tiep theo
        refill_pool_and_warm_mic(&app_for_refill);
    });

    Ok(())
}

/// Goi sau khi session ket thuc: trigger pre-connect WS + warm mic cho session ke tiep
fn refill_pool_and_warm_mic(app: &tauri::AppHandle) {
    if let Some(pipeline_state) = app.try_state::<std::sync::Mutex<VoicePipeline>>() {
        if let Ok(p) = pipeline_state.lock() {
            log::info!("[voice] Re-fill: trigger pre-connect + warm mic cho session tiep theo");
            p.trigger_preconnect();
            p.trigger_warm_mic();
        }
    }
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
