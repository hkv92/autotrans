use tauri::{AppHandle, Manager, WebviewWindowBuilder};

/// Tao overlay window (goi 1 lan khi app khoi dong)
/// Window se tu dong resize theo noi dung
pub fn create_voice_overlay(app_handle: &AppHandle) {
    let builder = WebviewWindowBuilder::new(
        app_handle,
        "voice_overlay",
        tauri::WebviewUrl::App("index.html".into()), // Dung index.html, detect label trong JS
    )
    .title("Voice Recording")
    .resizable(false)
    // KHONG set inner_size - de window tu dong resize theo noi dung
    .shadow(false) // Tat shadow de tranh vien ngoai
    .maximizable(false)
    .minimizable(false)
    .closable(false)
    .accept_first_mouse(true)
    .decorations(false)
    .always_on_top(true)
    .skip_taskbar(true)
    .transparent(true)
    .focused(false)
    .visible(false); // An mac dinh

    match builder.build() {
        Ok(_window) => {
            log::info!("✅ Voice overlay window created (hidden)");
        }
        Err(e) => {
            log::error!("❌ Failed to create voice overlay window: {}", e);
        }
    }
}

/// Tinh toan vi tri overlay (giua man hinh, phia duoi)
fn calculate_overlay_position(app_handle: &AppHandle) -> Option<(f64, f64)> {
    // Lay monitor hien tai (primary monitor)
    let monitor = app_handle.primary_monitor().ok()??;
    let scale = monitor.scale_factor();

    let monitor_x = monitor.position().x as f64 / scale;
    let monitor_y = monitor.position().y as f64 / scale;
    let monitor_width = monitor.size().width as f64 / scale;
    let monitor_height = monitor.size().height as f64 / scale;

    // Lay kich thuoc window hien tai
    let overlay_window = app_handle.get_webview_window("voice_overlay")?;
    let window_size = overlay_window.outer_size().ok()?;
    let overlay_width = window_size.width as f64 / scale;
    let overlay_height = window_size.height as f64 / scale;

    // Giua man hinh, phia duoi (cach day 60px)
    let x = monitor_x + (monitor_width - overlay_width) / 2.0;
    let y = monitor_y + monitor_height - overlay_height - 60.0;

    Some((x, y))
}

/// Hien thi overlay window
pub fn show_voice_overlay(app_handle: &AppHandle) {
    if let Some(overlay_window) = app_handle.get_webview_window("voice_overlay") {
        // Cap nhat vi tri truoc khi show
        if let Some((x, y)) = calculate_overlay_position(app_handle) {
            let _ = overlay_window.set_position(tauri::Position::Logical(tauri::LogicalPosition { x, y }));
        }

        let _ = overlay_window.show();
        log::info!("👁️ Voice overlay shown");
    }
}

/// An overlay window
pub fn hide_voice_overlay(app_handle: &AppHandle) {
    if let Some(overlay_window) = app_handle.get_webview_window("voice_overlay") {
        let _ = overlay_window.hide();
        log::info!("🙈 Voice overlay hidden");
    }
}
