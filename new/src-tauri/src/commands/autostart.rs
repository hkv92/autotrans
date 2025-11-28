use tauri::AppHandle;
use tauri_plugin_autostart::ManagerExt;

#[tauri::command]
pub async fn enable_autostart(app: AppHandle) -> Result<(), String> {
    let autostart = app.autolaunch();
    autostart.enable().map_err(|e| e.to_string())?;
    log::info!("✅ Autostart enabled");
    Ok(())
}

#[tauri::command]
pub async fn disable_autostart(app: AppHandle) -> Result<(), String> {
    let autostart = app.autolaunch();
    autostart.disable().map_err(|e| e.to_string())?;
    log::info!("❌ Autostart disabled");
    Ok(())
}

#[tauri::command]
pub async fn is_autostart_enabled(app: AppHandle) -> Result<bool, String> {
    let autostart = app.autolaunch();
    let enabled = autostart.is_enabled().map_err(|e| e.to_string())?;
    log::info!("🔍 Autostart status: {}", enabled);
    Ok(enabled)
}
