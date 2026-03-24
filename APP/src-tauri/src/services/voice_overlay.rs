use tauri::{AppHandle, Manager, WebviewWindowBuilder};
use tauri_plugin_store::StoreExt;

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
    // Set initial size nho de tranh window qua lon khi tinh toan vi tri
    .inner_size(320.0, 120.0)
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

    // Doc settings de lay bottom offset
    let store = app_handle.store("settings.json").ok()?;
    let settings_value = store.get("settings")?;
    let settings: crate::services::settings::Settings = serde_json::from_value(settings_value.clone()).ok()?;
    let bottom_offset = settings.voice_overlay_bottom_offset;

    // Giua man hinh ngang, cach day man hinh theo config
    let x = monitor_x + (monitor_width - overlay_width) / 2.0;
    let y = monitor_y + monitor_height - overlay_height - bottom_offset;

    log::info!("[overlay] Monitor: {}x{} at ({}, {}), scale={}", monitor_width, monitor_height, monitor_x, monitor_y, scale);
    log::info!("[overlay] Window size: {}x{}", overlay_width, overlay_height);
    log::info!("[overlay] Bottom offset from settings: {}px", bottom_offset);
    log::info!("[overlay] Calculated position: ({}, {})", x, y);

    Some((x, y))
}

/// Hien thi overlay window
pub fn show_voice_overlay(app_handle: &AppHandle) {
    if let Some(overlay_window) = app_handle.get_webview_window("voice_overlay") {
        // Show window truoc de no render content
        let _ = overlay_window.show();

        // Clone app_handle de dung trong async task
        let app_handle_clone = app_handle.clone();

        // Doi 100ms de window render xong, roi moi tinh toan vi tri
        std::thread::spawn(move || {
            std::thread::sleep(std::time::Duration::from_millis(100));

            if let Some((x, y)) = calculate_overlay_position(&app_handle_clone) {
                if let Some(window) = app_handle_clone.get_webview_window("voice_overlay") {
                    let _ = window.set_position(tauri::Position::Logical(tauri::LogicalPosition { x, y }));
                }
            }
        });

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
