//! Luong xu ly khi bam phim tat. Toan bo chay trong Rust, khong phu thuoc cua so giao dien.
//! - translate: doc clipboard -> dich -> mo popup
//! - replace:   copy phan dang chon -> dich -> ghi clipboard -> dan
//! - transcribe: bat/tat ghi am (toggle hoac bam giu)

use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::Mutex;
use std::time::Duration;

use tauri::{AppHandle, Emitter, Manager};
use tokio::sync::mpsc::{unbounded_channel, UnboundedReceiver, UnboundedSender};

use crate::commands::settings::get_settings;
use crate::services::clipboard::{keyboard, ClipboardService};
use crate::services::settings::{ACTION_REPLACE, ACTION_TRANSCRIBE, ACTION_TRANSLATE};
use crate::services::translation::{TranslationResult, TranslationService};
use crate::services::voice_to_text::pipeline::run_recording_session;
use crate::services::voice_to_text::{RecordingState, VoicePipeline};

/// Cho popup xoa trang thai cu truoc khi nhan ket qua moi.
const POPUP_RESET_DELAY: Duration = Duration::from_millis(50);
/// Cho popup xu ly du lieu truoc khi hien.
const POPUP_INIT_DELAY: Duration = Duration::from_millis(50);
/// Cho clipboard cap nhat sau khi copy.
const COPY_SETTLE_DELAY: Duration = Duration::from_millis(50);
/// Cho clipboard cap nhat truoc khi dan.
const PASTE_SETTLE_DELAY: Duration = Duration::from_millis(100);

pub struct WorkflowState {
    /// Su kien phim ghi am (true = nhan, false = nha), xu ly lan luot theo thu tu.
    voice_tx: UnboundedSender<bool>,
    translating: AtomicBool,
    replacing: AtomicBool,
}

/// Dat co `busy` khi bat dau, tu go khi ra khoi pham vi (ke ca khi loi).
struct BusyGuard<'a>(&'a AtomicBool);

impl<'a> BusyGuard<'a> {
    fn acquire(flag: &'a AtomicBool) -> Option<Self> {
        if flag.swap(true, Ordering::SeqCst) {
            None
        } else {
            Some(Self(flag))
        }
    }
}

impl Drop for BusyGuard<'_> {
    fn drop(&mut self) {
        self.0.store(false, Ordering::SeqCst);
    }
}

/// Goi mot lan luc khoi dong, truoc khi dang ky phim tat.
pub fn init(app: &AppHandle) {
    let (voice_tx, voice_rx) = unbounded_channel();
    app.manage(WorkflowState {
        voice_tx,
        translating: AtomicBool::new(false),
        replacing: AtomicBool::new(false),
    });
    tauri::async_runtime::spawn(voice_loop(app.clone(), voice_rx));
}

/// Diem vao duy nhat cho moi phim tat. Khong block: viec nang chuyen sang task rieng.
pub fn on_hotkey(app: &AppHandle, action: &str, pressed: bool) {
    let Some(state) = app.try_state::<WorkflowState>() else {
        log::warn!("[Workflow] Chua khoi tao, bo qua phim '{}'", action);
        return;
    };

    match action {
        ACTION_TRANSCRIBE => {
            let _ = state.voice_tx.send(pressed);
        }
        ACTION_TRANSLATE if pressed => {
            tauri::async_runtime::spawn(run_translate(app.clone()));
        }
        ACTION_REPLACE if pressed => {
            tauri::async_runtime::spawn(run_replace(app.clone()));
        }
        _ => {}
    }
}

// ── Dich ────────────────────────────────────────────────────────

async fn run_translate(app: AppHandle) {
    let state = app.state::<WorkflowState>();
    let Some(_busy) = BusyGuard::acquire(&state.translating) else {
        log::info!("[Workflow] Dich dang chay, bo qua");
        return;
    };

    if let Err(e) = translate_and_show(&app).await {
        log::error!("[Workflow] Dich that bai: {}", e);
    }
}

async fn translate_and_show(app: &AppHandle) -> Result<(), String> {
    let text = read_clipboard(app).await?;
    if text.trim().is_empty() {
        log::info!("[Workflow] Clipboard trong, khong co gi de dich");
        return Ok(());
    }

    let result = translate(app, &text).await?;
    show_popup(app, &result).await
}

// ── Thay the ────────────────────────────────────────────────────

async fn run_replace(app: AppHandle) {
    let state = app.state::<WorkflowState>();
    let Some(_busy) = BusyGuard::acquire(&state.replacing) else {
        log::info!("[Workflow] Thay the dang chay, bo qua");
        return;
    };

    if let Err(e) = replace_selection(&app).await {
        log::error!("[Workflow] Thay the that bai: {}", e);
    }
}

async fn replace_selection(app: &AppHandle) -> Result<(), String> {
    blocking(keyboard::copy_text).await??;
    tokio::time::sleep(COPY_SETTLE_DELAY).await;

    let text = read_clipboard(app).await?;
    if text.trim().is_empty() {
        log::warn!("[Workflow] Khong copy duoc van ban (da boi den doan can thay chua?)");
        return Ok(());
    }

    let result = translate(app, &text).await?;

    let translated = result.translated_text.clone();
    let app_for_clipboard = app.clone();
    blocking(move || app_for_clipboard.state::<ClipboardService>().set_text(&translated)).await??;
    tokio::time::sleep(PASTE_SETTLE_DELAY).await;

    blocking(keyboard::paste_text).await??;
    Ok(())
}

// ── Ghi am ──────────────────────────────────────────────────────

async fn voice_loop(app: AppHandle, mut rx: UnboundedReceiver<bool>) {
    while let Some(pressed) = rx.recv().await {
        handle_voice(&app, pressed).await;
    }
}

/// Bam giu: nhan = bat dau, nha = dung. Toggle: moi lan nhan doi trang thai, nha bi bo qua.
async fn handle_voice(app: &AppHandle, pressed: bool) {
    let Some(pipeline) = app.try_state::<Mutex<VoicePipeline>>() else {
        log::warn!("[Workflow] Chua co pipeline ghi am");
        return;
    };

    let (state, push_to_talk) = match pipeline.lock() {
        Ok(p) => (p.get_state(), p.get_config().push_to_talk),
        Err(e) => {
            log::error!("[Workflow] Pipeline ghi am bi khoa loi: {}", e);
            return;
        }
    };

    let can_start = matches!(state, RecordingState::Idle | RecordingState::Error(_));
    let is_active = matches!(state, RecordingState::Connecting | RecordingState::Recording);

    let start = pressed && can_start;
    let stop = if push_to_talk { !pressed && is_active } else { pressed && is_active };

    if start {
        let ctx = match pipeline.lock().map_err(|e| e.to_string()).and_then(|p| p.prepare_session()) {
            Ok(ctx) => ctx,
            Err(e) => {
                log::warn!("[Workflow] Khong bat dau ghi am duoc: {}", e);
                return;
            }
        };
        if let Err(e) = run_recording_session(ctx).await {
            log::error!("[Workflow] Ghi am loi: {}", e);
        }
    } else if stop {
        let result = pipeline.lock().map_err(|e| e.to_string()).and_then(|p| p.stop_recording());
        if let Err(e) = result {
            log::warn!("[Workflow] Khong dung ghi am duoc: {}", e);
        }
    }
}

// ── Dung chung ──────────────────────────────────────────────────

/// Chay tac vu blocking (clipboard, gia lap phim) ngoai luong async.
async fn blocking<T, F>(f: F) -> Result<T, String>
where
    T: Send + 'static,
    F: FnOnce() -> T + Send + 'static,
{
    tauri::async_runtime::spawn_blocking(f)
        .await
        .map_err(|e| e.to_string())
}

async fn read_clipboard(app: &AppHandle) -> Result<String, String> {
    let app = app.clone();
    blocking(move || app.state::<ClipboardService>().get_text()).await?
}

async fn translate(app: &AppHandle, text: &str) -> Result<TranslationResult, String> {
    let settings = get_settings(app.clone()).await?;
    let service = TranslationService::new(
        settings.googleTranslateEndpoint.clone(),
        settings.requestTimeoutMs as u64,
    );
    let result = service
        .translate_smart(text.trim(), &settings.primaryLanguage, &settings.secondaryLanguage)
        .await;

    if result.is_success {
        Ok(result)
    } else {
        Err(result.error_message.unwrap_or_else(|| "Dich that bai".to_string()))
    }
}

/// An popup cu, gui ket qua moi, roi hien lai de popup luon bat dau tu trang thai sach.
async fn show_popup(app: &AppHandle, result: &TranslationResult) -> Result<(), String> {
    let popup = app
        .get_webview_window("popup")
        .ok_or_else(|| "Khong tim thay cua so popup".to_string())?;

    popup.hide().map_err(|e| e.to_string())?;
    tokio::time::sleep(POPUP_RESET_DELAY).await;
    popup.emit("translation-result", result).map_err(|e| e.to_string())?;
    tokio::time::sleep(POPUP_INIT_DELAY).await;
    popup.show().map_err(|e| e.to_string())?;
    popup.set_focus().map_err(|e| e.to_string())?;
    Ok(())
}
