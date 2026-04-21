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
        primaryLanguage: settings_obj.get("primaryLanguage")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.primaryLanguage.clone()),
        
        secondaryLanguage: settings_obj.get("secondaryLanguage")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.secondaryLanguage.clone()),
        
        translateShortcut: settings_obj.get("translateShortcut")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.translateShortcut.clone()),
        
        replaceShortcut: settings_obj.get("replaceShortcut")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.replaceShortcut.clone()),
        
        useWin32Hotkeys: settings_obj.get("useWin32Hotkeys")
            .and_then(|v| v.as_bool())
            .or(defaults.useWin32Hotkeys),
        
        win32TranslateShortcut: settings_obj.get("win32TranslateShortcut")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .or_else(|| defaults.win32TranslateShortcut.clone()),
        
        win32ReplaceShortcut: settings_obj.get("win32ReplaceShortcut")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .or_else(|| defaults.win32ReplaceShortcut.clone()),
        
        autoCloseSeconds: settings_obj.get("autoCloseSeconds")
            .and_then(|v| v.as_u64().map(|n| n as u32))
            .unwrap_or(defaults.autoCloseSeconds),
        
        rememberPosition: settings_obj.get("rememberPosition")
            .and_then(|v| v.as_bool())
            .unwrap_or(defaults.rememberPosition),
        
        popupLeft: settings_obj.get("popupLeft")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.popupLeft),
        
        popupTop: settings_obj.get("popupTop")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.popupTop),
        
        popupWidth: settings_obj.get("popupWidth")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.popupWidth),
        
        popupHeight: settings_obj.get("popupHeight")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.popupHeight),
        
        pinned: settings_obj.get("pinned")
            .and_then(|v| v.as_bool())
            .unwrap_or(defaults.pinned),
        
        locked: settings_obj.get("locked")
            .and_then(|v| v.as_bool())
            .unwrap_or(defaults.locked),
        
        googleTranslateEndpoint: settings_obj.get("googleTranslateEndpoint")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.googleTranslateEndpoint.clone()),
        
        requestTimeoutMs: settings_obj.get("requestTimeoutMs")
            .and_then(|v| v.as_u64().map(|n| n as u32))
            .unwrap_or(defaults.requestTimeoutMs),
        
        appVersion: settings_obj.get("appVersion")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| defaults.appVersion.clone()),
        
        autostart: settings_obj.get("autostart")
            .and_then(|v| v.as_bool())
            .unwrap_or(defaults.autostart),

        voice: settings_obj.get("voice")
            .and_then(|v| serde_json::from_value(v.clone()).ok())
            .or_else(|| defaults.voice.clone()),

        voiceOverlayBottomOffset: settings_obj.get("voiceOverlayBottomOffset")
            .and_then(|v| v.as_f64())
            .unwrap_or(defaults.voiceOverlayBottomOffset),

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
            ("primaryLanguage", &settings.primaryLanguage),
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
    
    let use_win32 = settings.useWin32Hotkeys.unwrap_or(false).to_string();
    log_with_context(log::Level::Debug, "Settings loaded field-by-field", &[
        ("useWin32Hotkeys", &use_win32),
        ("primaryLanguage", &settings.primaryLanguage),
        ("is_first_run", &is_first_run.to_string()),
    ]);
    tracker.complete();
    Ok(settings)
}

#[tauri::command]
pub async fn save_settings(app: AppHandle, settings: Settings) -> Result<(), String> {
    let use_win32 = settings.useWin32Hotkeys.unwrap_or(false).to_string();
    let tracker = PerfTracker::new("save_settings")
        .with_context("useWin32Hotkeys", &use_win32)
        .with_context("primaryLanguage", &settings.primaryLanguage);

    log::info!("[save_settings] voiceOverlayBottomOffset = {}", settings.voiceOverlayBottomOffset);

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

    let use_win32_log = settings.useWin32Hotkeys.unwrap_or(false).to_string();
    log_with_context(log::Level::Info, "Settings saved and event emitted", &[
        ("useWin32Hotkeys", &use_win32_log),
    ]);
    tracker.complete();
    Ok(())
}

/// Validate settings before saving
fn validate_settings(settings: &Settings) -> Result<(), String> {
    // Validate languages
    if settings.primaryLanguage.is_empty() {
        return Err("Primary language cannot be empty".to_string());
    }
    if settings.secondaryLanguage.is_empty() {
        return Err("Secondary language cannot be empty".to_string());
    }
    
    // Validate shortcuts
    if settings.translateShortcut.is_empty() {
        return Err("Translate shortcut cannot be empty".to_string());
    }
    if settings.replaceShortcut.is_empty() {
        return Err("Replace shortcut cannot be empty".to_string());
    }
    
    // Validate popup dimensions - MINIMAL constraints only (prevent crash)
    // Allow very small sizes and no upper limit - user controls their popup
    const MIN_POPUP_WIDTH: f64 = 50.0;   // Lowered from 100
    const MIN_POPUP_HEIGHT: f64 = 50.0;  // Lowered from 100
    // NO MAX LIMIT - removed to allow user freedom
    
    if settings.popupWidth < MIN_POPUP_WIDTH {
        return Err(format!(
            "Popup width must be at least {} pixels (got: {})",
            MIN_POPUP_WIDTH, settings.popupWidth
        ));
    }
    if settings.popupHeight < MIN_POPUP_HEIGHT {
        return Err(format!(
            "Popup height must be at least {} pixels (got: {})",
            MIN_POPUP_HEIGHT, settings.popupHeight
        ));
    }
    
    // NO position validation - allow popup anywhere, even off-screen
    
    // Validate endpoint URL
    if settings.googleTranslateEndpoint.is_empty() {
        return Err("Google Translate endpoint cannot be empty".to_string());
    }
    if !settings.googleTranslateEndpoint.starts_with("http") {
        return Err("Google Translate endpoint must be a valid URL".to_string());
    }
    
    // Validate timeout
    if settings.requestTimeoutMs == 0 || settings.requestTimeoutMs > 300000 {
        return Err("Request timeout must be between 1ms and 300s".to_string());
    }
    
    Ok(())
}

/// Handle side effects when settings change
async fn handle_settings_changes(_app: &AppHandle, old: &Settings, new: &Settings) {
    // Log what changed
    if old.useWin32Hotkeys != new.useWin32Hotkeys {
        log_with_context(log::Level::Info, "Hotkey mode changed", &[
            ("old", &format!("{:?}", old.useWin32Hotkeys)),
            ("new", &format!("{:?}", new.useWin32Hotkeys)),
        ]);
    }
    
    if old.translateShortcut != new.translateShortcut {
        log_with_context(log::Level::Info, "Translate shortcut changed", &[
            ("old", &old.translateShortcut),
            ("new", &new.translateShortcut),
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
        ("primaryLanguage", &default_settings.primaryLanguage),
    ]);
    tracker.complete();
    Ok(default_settings)
}
