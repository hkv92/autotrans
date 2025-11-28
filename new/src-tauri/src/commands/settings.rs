use crate::services::settings::Settings;
use crate::services::window_manager::WindowManager;
use crate::services::logger::{log_with_context, log_failed, PerfTracker};
use tauri::{AppHandle, Manager};
use tauri_plugin_store::StoreExt;

#[tauri::command]
pub async fn get_settings(app: AppHandle) -> Result<Settings, String> {
    let tracker = PerfTracker::new("get_settings");
    
    let store = app
        .store("settings.json")
        .map_err(|e| {
            let error = format!("Failed to access store: {}", e);
            log_failed("get_settings", &error);
            error
        })?;

    // Try to load settings from store
    let settings_value = store.get("settings");
    
    if let Some(value) = settings_value {
        // Deserialize from store
        let settings: Settings = serde_json::from_value(value.clone())
            .map_err(|e| {
                let error = format!("Failed to parse settings: {}", e);
                log_failed("get_settings", &error);
                error
            })?;
        
        let use_win32 = settings.use_win32_hotkeys.unwrap_or(false).to_string();
        log_with_context(log::Level::Debug, "Settings loaded from store", &[
            ("use_win32_hotkeys", &use_win32),
            ("primary_language", &settings.primary_language),
        ]);
        tracker.complete();
        Ok(settings)
    } else {
        // Return default settings
        let default_settings = Settings::default();
        
        // Save default settings to store
        store.set("settings", serde_json::to_value(&default_settings).unwrap());
        store.save().map_err(|e| {
            let error = format!("Failed to save default settings: {}", e);
            log_failed("get_settings", &error);
            error
        })?;
        
        log_with_context(log::Level::Info, "Created default settings", &[
            ("primary_language", &default_settings.primary_language),
        ]);
        tracker.complete();
        Ok(default_settings)
    }
}

#[tauri::command]
pub async fn save_settings(app: AppHandle, settings: Settings) -> Result<(), String> {
    let use_win32 = settings.use_win32_hotkeys.unwrap_or(false).to_string();
    let tracker = PerfTracker::new("save_settings")
        .with_context("use_win32_hotkeys", &use_win32)
        .with_context("primary_language", &settings.primary_language);
    
    let store = app
        .store("settings.json")
        .map_err(|e| {
            let error = format!("Failed to access store: {}", e);
            log_failed("save_settings", &error);
            error
        })?;

    // Serialize and save to store
    let value = serde_json::to_value(&settings)
        .map_err(|e| {
            let error = format!("Failed to serialize settings: {}", e);
            log_failed("save_settings", &error);
            error
        })?;
    
    store.set("settings", value);
    store.save().map_err(|e| {
        let error = format!("Failed to save settings: {}", e);
        log_failed("save_settings", &error);
        error
    })?;

    // Use WindowManager to emit event to all windows
    let window_manager = app.state::<WindowManager>();
    window_manager.emit_to_all("settings-changed", &settings)
        .map_err(|e| {
            let error = format!("Failed to emit settings-changed event: {}", e);
            log_with_context(log::Level::Warn, "Event emission failed", &[("error", &e)]);
            error
        })?;

    let use_win32_log = settings.use_win32_hotkeys.unwrap_or(false).to_string();
    log_with_context(log::Level::Info, "Settings saved and event emitted", &[
        ("use_win32_hotkeys", &use_win32_log),
    ]);
    tracker.complete();
    Ok(())
}

#[tauri::command]
pub async fn reset_settings(app: AppHandle) -> Result<Settings, String> {
    let tracker = PerfTracker::new("reset_settings");
    
    let store = app
        .store("settings.json")
        .map_err(|e| {
            let error = format!("Failed to access store: {}", e);
            log_failed("reset_settings", &error);
            error
        })?;

    let default_settings = Settings::default();
    
    let value = serde_json::to_value(&default_settings)
        .map_err(|e| {
            let error = format!("Failed to serialize settings: {}", e);
            log_failed("reset_settings", &error);
            error
        })?;
    
    store.set("settings", value);
    store.save().map_err(|e| {
        let error = format!("Failed to save settings: {}", e);
        log_failed("reset_settings", &error);
        error
    })?;

    // Use WindowManager to emit event after reset
    let window_manager = app.state::<WindowManager>();
    window_manager.emit_to_all("settings-changed", &default_settings)
        .map_err(|e| {
            let error = format!("Failed to emit settings-changed event: {}", e);
            log_with_context(log::Level::Warn, "Event emission failed", &[("error", &e)]);
            error
        })?;

    log_with_context(log::Level::Info, "Settings reset to defaults", &[
        ("primary_language", &default_settings.primary_language),
    ]);
    tracker.complete();
    Ok(default_settings)
}
