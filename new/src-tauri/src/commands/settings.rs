use crate::services::settings::Settings;
use tauri::{AppHandle, Emitter};
use tauri_plugin_store::StoreExt;

#[tauri::command]
pub async fn get_settings(app: AppHandle) -> Result<Settings, String> {
    let store = app
        .store("settings.json")
        .map_err(|e| format!("Failed to access store: {}", e))?;

    // Try to load settings from store
    let settings_value = store.get("settings");
    
    if let Some(value) = settings_value {
        // Deserialize from store
        let settings: Settings = serde_json::from_value(value.clone())
            .map_err(|e| format!("Failed to parse settings: {}", e))?;
        Ok(settings)
    } else {
        // Return default settings
        let default_settings = Settings::default();
        
        // Save default settings to store
        store.set("settings", serde_json::to_value(&default_settings).unwrap());
        store.save().map_err(|e| format!("Failed to save default settings: {}", e))?;
        
        Ok(default_settings)
    }
}

#[tauri::command]
pub async fn save_settings(app: AppHandle, settings: Settings) -> Result<(), String> {
    let store = app
        .store("settings.json")
        .map_err(|e| format!("Failed to access store: {}", e))?;

    // Serialize and save to store
    let value = serde_json::to_value(&settings)
        .map_err(|e| format!("Failed to serialize settings: {}", e))?;
    
    store.set("settings", value);
    store.save().map_err(|e| format!("Failed to save settings: {}", e))?;

    // Emit settings-changed event to all windows (main + popup)
    log::info!("Settings saved, emitting settings-changed event");
    app.emit("settings-changed", &settings)
        .map_err(|e| format!("Failed to emit settings-changed event: {}", e))?;

    Ok(())
}

#[tauri::command]
pub async fn reset_settings(app: AppHandle) -> Result<Settings, String> {
    let store = app
        .store("settings.json")
        .map_err(|e| format!("Failed to access store: {}", e))?;

    let default_settings = Settings::default();
    
    let value = serde_json::to_value(&default_settings)
        .map_err(|e| format!("Failed to serialize settings: {}", e))?;
    
    store.set("settings", value);
    store.save().map_err(|e| format!("Failed to save settings: {}", e))?;

    // Emit settings-changed event after reset
    log::info!("Settings reset, emitting settings-changed event");
    app.emit("settings-changed", &default_settings)
        .map_err(|e| format!("Failed to emit settings-changed event: {}", e))?;

    Ok(default_settings)
}
