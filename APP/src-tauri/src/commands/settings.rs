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

    // Load settings field-by-field with fallback to defaults
    // This approach is resilient to schema changes and missing fields
    let defaults = Settings::default();
    
    // Get the settings object and clone it to avoid lifetime issues
    let is_first_run = store.get("settings").is_none();
    let settings_obj = match store.get("settings") {
        Some(v) => v.as_object().cloned().unwrap_or_else(|| serde_json::Map::new()),
        None => serde_json::Map::new(),
    };
    
    let settings = Settings {
        primary_language: settings_obj.get("primary_language")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.primary_language.clone()),
        
        secondary_language: settings_obj.get("secondary_language")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.secondary_language.clone()),
        
        translate_shortcut: settings_obj.get("translate_shortcut")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.translate_shortcut.clone()),
        
        replace_shortcut: settings_obj.get("replace_shortcut")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.replace_shortcut.clone()),
        
        use_win32_hotkeys: settings_obj.get("use_win32_hotkeys")
            .and_then(|v| v.as_bool())
            .or(defaults.use_win32_hotkeys),
        
        win32_translate_shortcut: settings_obj.get("win32_translate_shortcut")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .or_else(|| defaults.win32_translate_shortcut.clone()),
        
        win32_replace_shortcut: settings_obj.get("win32_replace_shortcut")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .or_else(|| defaults.win32_replace_shortcut.clone()),
        
        auto_close_seconds: settings_obj.get("auto_close_seconds")
            .and_then(|v| v.as_u64().map(|n| n as u32))
            .unwrap_or(defaults.auto_close_seconds),
        
        remember_position: settings_obj.get("remember_position")
            .and_then(|v| v.as_bool())
            .unwrap_or(defaults.remember_position),
        
        popup_left: settings_obj.get("popup_left")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.popup_left),
        
        popup_top: settings_obj.get("popup_top")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.popup_top),
        
        popup_width: settings_obj.get("popup_width")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.popup_width),
        
        popup_height: settings_obj.get("popup_height")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.popup_height),
        
        pinned: settings_obj.get("pinned")
            .and_then(|v| v.as_bool())
            .unwrap_or(defaults.pinned),
        
        locked: settings_obj.get("locked")
            .and_then(|v| v.as_bool())
            .unwrap_or(defaults.locked),
        
        google_translate_endpoint: settings_obj.get("google_translate_endpoint")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.google_translate_endpoint.clone()),
        
        request_timeout_ms: settings_obj.get("request_timeout_ms")
            .and_then(|v| v.as_u64().map(|n| n as u32))
            .unwrap_or(defaults.request_timeout_ms),
        
        app_version: settings_obj.get("app_version")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.app_version.clone()),
        
        autostart: settings_obj.get("autostart")
            .and_then(|v| v.as_bool())
            .unwrap_or(defaults.autostart),

        voice: settings_obj.get("voice")
            .and_then(|v| serde_json::from_value(v.clone()).ok())
            .or_else(|| defaults.voice.clone()),

        voice_overlay_bottom_offset: settings_obj.get("voice_overlay_bottom_offset")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.voice_overlay_bottom_offset),

        // Load bindings - deserialize HashMap
        bindings: settings_obj.get("bindings")
            .and_then(|v| {
                let obj = v.as_object()?;
                let mut map = std::collections::HashMap::new();
                for (key, val) in obj {
                    if let Ok(binding) = serde_json::from_value::<crate::services::settings::ShortcutBinding>(val.clone()) {
                        map.insert(key.clone(), binding);
                    }
                }
                if map.is_empty() {
                    None
                } else {
                    Some(map)
                }
            })
            .unwrap_or_else(|| defaults.bindings.clone()),
    };
    
    // If first run (no settings file), save defaults
    if is_first_run {
        log_with_context(log::Level::Info, "First run detected, saving default settings", &[
            ("primary_language", &settings.primary_language),
        ]);
        
        let value = serde_json::to_value(&settings)
            .map_err(|e| {
                let error = format!("Failed to serialize default settings: {}", e);
                log_failed("get_settings", &error);
                error
            })?;
        
        store.set("settings", value);
        store.save().map_err(|e| {
            let error = format!("Failed to save default settings: {}", e);
            log_failed("get_settings", &error);
            error
        })?;
        
        log_with_context(log::Level::Info, "Default settings saved successfully", &[]);
    }
    
    let use_win32 = settings.use_win32_hotkeys.unwrap_or(false).to_string();
    log_with_context(log::Level::Debug, "Settings loaded field-by-field", &[
        ("use_win32_hotkeys", &use_win32),
        ("primary_language", &settings.primary_language),
        ("is_first_run", &is_first_run.to_string()),
    ]);
    tracker.complete();
    Ok(settings)
}

#[tauri::command]
pub async fn save_settings(app: AppHandle, settings: Settings) -> Result<(), String> {
    let use_win32 = settings.use_win32_hotkeys.unwrap_or(false).to_string();
    let tracker = PerfTracker::new("save_settings")
        .with_context("use_win32_hotkeys", &use_win32)
        .with_context("primary_language", &settings.primary_language);

    log::info!("[save_settings] voice_overlay_bottom_offset = {}", settings.voice_overlay_bottom_offset);

    let store = app
        .store("settings.json")
        .map_err(|e| {
            let error = format!("Failed to access store: {}", e);
            log_failed("save_settings", &error);
            error
        })?;

    // Get old settings to detect changes
    let old_settings = get_settings(app.clone()).await.ok();
    
    // Validate settings before saving
    validate_settings(&settings)?;
    
    // Serialize and save to nested object (keep format consistent with load)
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
    
    // Handle side effects based on what changed
    if let Some(ref old) = old_settings {
        handle_settings_changes(&app, old, &settings).await;
    }

    // Update VoicePipeline with new voice config
    if let Some(ref voice_config) = settings.voice {
        if let Some(pipeline) = app.try_state::<std::sync::Mutex<crate::services::voice_to_text::VoicePipeline>>() {
            if let Ok(p) = pipeline.lock() {
                p.update_config(voice_config.clone());
                log_with_context(log::Level::Info, "Voice config updated in pipeline", &[
                    ("has_api_key", &(!voice_config.soniox_api_key.is_empty()).to_string()),
                ]);
            }
        }
    }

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

/// Validate settings before saving
fn validate_settings(settings: &Settings) -> Result<(), String> {
    // Validate languages
    if settings.primary_language.is_empty() {
        return Err("Primary language cannot be empty".to_string());
    }
    if settings.secondary_language.is_empty() {
        return Err("Secondary language cannot be empty".to_string());
    }
    
    // Validate shortcuts
    if settings.translate_shortcut.is_empty() {
        return Err("Translate shortcut cannot be empty".to_string());
    }
    if settings.replace_shortcut.is_empty() {
        return Err("Replace shortcut cannot be empty".to_string());
    }
    
    // Validate popup dimensions - MINIMAL constraints only (prevent crash)
    // Allow very small sizes and no upper limit - user controls their popup
    const MIN_POPUP_WIDTH: f64 = 50.0;   // Lowered from 100
    const MIN_POPUP_HEIGHT: f64 = 50.0;  // Lowered from 100
    // NO MAX LIMIT - removed to allow user freedom
    
    if settings.popup_width < MIN_POPUP_WIDTH {
        return Err(format!(
            "Popup width must be at least {} pixels (got: {})",
            MIN_POPUP_WIDTH, settings.popup_width
        ));
    }
    if settings.popup_height < MIN_POPUP_HEIGHT {
        return Err(format!(
            "Popup height must be at least {} pixels (got: {})",
            MIN_POPUP_HEIGHT, settings.popup_height
        ));
    }
    
    // NO position validation - allow popup anywhere, even off-screen
    
    // Validate endpoint URL
    if settings.google_translate_endpoint.is_empty() {
        return Err("Google Translate endpoint cannot be empty".to_string());
    }
    if !settings.google_translate_endpoint.starts_with("http") {
        return Err("Google Translate endpoint must be a valid URL".to_string());
    }
    
    // Validate timeout
    if settings.request_timeout_ms == 0 || settings.request_timeout_ms > 300000 {
        return Err("Request timeout must be between 1ms and 300s".to_string());
    }
    
    Ok(())
}

/// Handle side effects when settings change
async fn handle_settings_changes(app: &AppHandle, old: &Settings, new: &Settings) {
    // Log what changed
    if old.use_win32_hotkeys != new.use_win32_hotkeys {
        log_with_context(log::Level::Info, "Hotkey mode changed", &[
            ("old", &format!("{:?}", old.use_win32_hotkeys)),
            ("new", &format!("{:?}", new.use_win32_hotkeys)),
        ]);
    }
    
    if old.translate_shortcut != new.translate_shortcut {
        log_with_context(log::Level::Info, "Translate shortcut changed", &[
            ("old", &old.translate_shortcut),
            ("new", &new.translate_shortcut),
        ]);
    }
    
    if old.autostart != new.autostart {
        log_with_context(log::Level::Info, "Autostart setting changed", &[
            ("enabled", &new.autostart.to_string()),
        ]);
        
        // Note: Autostart is handled by tauri-plugin-autostart
        // Frontend can call enable/disable commands directly if needed
        // We just log the change here
    }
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
