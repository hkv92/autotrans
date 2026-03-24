use crate::services::hotkey::HotkeyManager;
use crate::services::settings::{Settings, ShortcutBinding};
use tauri::{AppHandle, State, Emitter};
use tauri_plugin_store::StoreExt;
use std::collections::HashMap;

#[derive(serde::Serialize)]
pub struct BindingResponse {
    pub success: bool,
    pub binding: Option<ShortcutBinding>,
    pub error: Option<String>,
}

/// Load bindings from store
fn load_bindings_from_store(app: &AppHandle) -> HashMap<String, ShortcutBinding> {
    let defaults = Settings::default();
    
    // Try to load from store
    if let Ok(store) = app.store("settings.json") {
        if let Some(settings_obj) = store.get("settings") {
            let settings_obj = settings_obj.as_object();
            if let Some(obj) = settings_obj {
                if let Some(bindings_val) = obj.get("bindings") {
                    let bindings_obj = bindings_val.as_object();
                    if let Some(bindings_map) = bindings_obj {
                        let mut bindings = HashMap::new();
                        for (key, value) in bindings_map {
                            if let Ok(binding) = serde_json::from_value::<ShortcutBinding>(value.clone()) {
                                bindings.insert(key.clone(), binding);
                            }
                        }
                        if !bindings.is_empty() {
                            return bindings;
                        }
                    }
                }
            }
        }
    }
    
    // Return defaults if not found in store
    defaults.bindings
}

/// Save bindings to store
fn save_bindings_to_store(app: &AppHandle, bindings: HashMap<String, ShortcutBinding>) -> Result<(), String> {
    let store = app.store("settings.json")
        .map_err(|e| format!("Failed to access store: {}", e))?;
    
    // Load existing settings
    let settings_obj = store.get("settings")
        .and_then(|v| v.as_object().cloned())
        .unwrap_or_default();
    
    // Update bindings
    let mut updated_settings = settings_obj;
    updated_settings.insert("bindings".to_string(), serde_json::to_value(&bindings).unwrap());
    
    store.set("settings", serde_json::to_value(&updated_settings).unwrap());
    store.save().map_err(|e| format!("Failed to save: {}", e))?;
    
    Ok(())
}

// ══════════════════════════════════════════════════════════════════
// PLUGIN-BASED HOTKEY COMMANDS (Cross-platform)
// ══════════════════════════════════════════════════════════════════

#[tauri::command]
pub async fn register_hotkey(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
    shortcut: String,
) -> Result<(), String> {
    manager.register_hotkey(&app, &shortcut)
}

#[tauri::command]
pub async fn unregister_hotkey(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
) -> Result<(), String> {
    manager.unregister_hotkey(&app)
}

#[tauri::command]
pub async fn get_current_hotkey(manager: State<'_, HotkeyManager>) -> Result<Option<String>, String> {
    Ok(manager.get_current_hotkey())
}

#[tauri::command]
pub async fn is_hotkey_registered(manager: State<'_, HotkeyManager>) -> Result<bool, String> {
    Ok(manager.is_registered())
}

// ══════════════════════════════════════════════════════════════════
// WIN32 HOTKEY COMMANDS (Windows-only)
// ══════════════════════════════════════════════════════════════════

#[cfg(target_os = "windows")]
use crate::services::hotkey_winhotkeys::HotkeyService;
#[cfg(target_os = "windows")]
use std::sync::Mutex;

/// Start Win32 hotkey service (setup event callback)
/// 
/// NOTE: win-hotkeys automatically starts message loop thread, no manual start needed.
/// This command only sets up the event emission callback.
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn start_win32_hotkeys(
    app: AppHandle,
    service: State<'_, Mutex<HotkeyService>>,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: start_win32_hotkeys (win-hotkeys implementation)");
    
    let service = service.inner().lock().map_err(|e| format!("Failed to lock service: {}", e))?;
    
    // Set callback to emit events to frontend
    let app_clone = app.clone();
    service.set_callback(move |name| {
        log::info!("🔥 WIN32: Hotkey '{}' pressed - Emitting event to frontend", name);
        if let Err(e) = app_clone.emit("win32-hotkey-pressed", name.clone()) {
            log::error!("❌ WIN32: Failed to emit event: {}", e);
        }
    });
    
    log::info!("✅ COMMAND: Win32 hotkey service ready (built-in message loop active)");
    Ok(())
}

/// Stop Win32 hotkey service (placeholder)
/// 
/// NOTE: win-hotkeys message loop continues in background (library design)
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn stop_win32_hotkeys(
    _service: State<'_, Mutex<HotkeyService>>,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: stop_win32_hotkeys");
    log::info!("   Note: win-hotkeys message loop continues in background");
    
    log::info!("✅ COMMAND: Win32 hotkeys will unregister on service drop");
    Ok(())
}

/// Register Win32 hotkey với win-hotkeys
/// 
/// Supports:
/// - Single keys: "F5", "Space", "A"
/// - Combinations: "Ctrl+T", "Shift+F5", "Ctrl+Shift+P"
/// 
/// Note: Double-press & media keys not yet implemented
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn register_win32_hotkey(
    service: State<'_, Mutex<HotkeyService>>,
    name: String,
    shortcut: String,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: register_win32_hotkey('{}', '{}')", name, shortcut);
    
    let service = service.inner().lock().map_err(|e| format!("Failed to lock service: {}", e))?;
    service.register(&name, &shortcut)?;
    
    log::info!("✅ COMMAND: Win32 hotkey '{}' registered", name);
    Ok(())
}

/// Unregister Win32 hotkey
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn unregister_win32_hotkey(
    service: State<'_, Mutex<HotkeyService>>,
    name: String,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: unregister_win32_hotkey('{}')", name);
    
    let service = service.inner().lock().map_err(|e| format!("Failed to lock service: {}", e))?;
    service.unregister(&name)?;
    
    log::info!("✅ COMMAND: Win32 hotkey '{}' unregistered", name);
    Ok(())
}

/// Pause Win32 hotkey matching (not supported)
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn pause_win32_hotkeys(
    _service: State<'_, Mutex<HotkeyService>>,
) -> Result<(), String> {
    log::warn!("⚠️  COMMAND: pause_win32_hotkeys - Not supported in win-hotkeys");
    Ok(())
}

/// Resume Win32 hotkey matching (not supported)
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn resume_win32_hotkeys(
    _service: State<'_, Mutex<HotkeyService>>,
) -> Result<(), String> {
    log::warn!("⚠️  COMMAND: resume_win32_hotkeys - Not supported in win-hotkeys");
    Ok(())
}

/// Check if Win32 hotkeys are paused (always false)
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn is_win32_hotkeys_paused(
    _service: State<'_, Mutex<HotkeyService>>,
) -> Result<bool, String> {
    Ok(false) // win-hotkeys doesn't support pause
}

/// Get Win32 hotkey statistics (placeholder)
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn get_win32_hotkey_stats(
    _service: State<'_, Mutex<HotkeyService>>,
) -> Result<serde_json::Value, String> {
    Ok(serde_json::json!({
        "message": "Stats not available in win-hotkeys implementation",
        "note": "Hotkeys registered but no detailed stats provided"
    }))
}

// ══════════════════════════════════════════════════════════════════
// BINDING COMMANDS (replaces translate_shortcut, replace_shortcut)
// ══════════════════════════════════════════════════════════════════

/// Get all bindings from settings
#[tauri::command]
pub fn get_bindings(app: AppHandle) -> Result<std::collections::HashMap<String, ShortcutBinding>, String> {
    Ok(load_bindings_from_store(&app))
}

/// Get default bindings
#[tauri::command]
pub fn get_default_bindings() -> Result<std::collections::HashMap<String, ShortcutBinding>, String> {
    let default_settings = Settings::default();
    Ok(default_settings.bindings)
}

/// Change a binding (id + new shortcut string)
#[tauri::command]
pub async fn change_binding(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
    id: String,
    binding: String,
) -> Result<BindingResponse, String> {
    if binding.trim().is_empty() {
        return Ok(BindingResponse {
            success: false,
            binding: None,
            error: Some("Binding cannot be empty".to_string()),
        });
    }

    // Load current bindings from store
    let mut bindings = load_bindings_from_store(&app);
    
    // Get the binding to modify
    let binding_to_modify = match bindings.get(&id).cloned() {
        Some(b) => b,
        None => {
            // Try to get from defaults
            let default_settings = Settings::default();
            match default_settings.bindings.get(&id).cloned() {
                Some(b) => b,
                None => {
                    return Ok(BindingResponse {
                        success: false,
                        binding: None,
                        error: Some(format!("Binding with id '{}' not found", id)),
                    });
                }
            }
        }
    };

    // Unregister the old binding if it was registered
    if let Err(e) = manager.unregister_hotkey(&app) {
        log::warn!("Failed to unregister old binding: {}", e);
    }

    // Validate and register the new binding
    if let Err(e) = manager.register_hotkey(&app, &binding) {
        // Try to re-register the old binding
        let _ = manager.register_hotkey(&app, &binding_to_modify.current_binding);
        
        return Ok(BindingResponse {
            success: false,
            binding: None,
            error: Some(format!("Failed to register new binding: {}", e)),
        });
    }

    // Update binding in settings
    let mut updated_binding = binding_to_modify;
    updated_binding.current_binding = binding.clone();
    bindings.insert(id.clone(), updated_binding.clone());
    
    // Save to store
    save_bindings_to_store(&app, bindings)?;

    // Emit events to notify frontend
    let _ = app.emit("binding-changed", &updated_binding);
    let _ = app.emit("hotkey-changed", &id);

    log::info!("✅ Binding '{}' changed to '{}'", id, binding);

    Ok(BindingResponse {
        success: true,
        binding: Some(updated_binding),
        error: None,
    })
}

/// Reset a binding to its default value
#[tauri::command]
pub async fn reset_binding(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
    id: String,
) -> Result<BindingResponse, String> {
    let default_settings = Settings::default();
    
    let default_binding = match default_settings.bindings.get(&id) {
        Some(b) => b.clone(),
        None => {
            return Ok(BindingResponse {
                success: false,
                binding: None,
                error: Some(format!("Default binding with id '{}' not found", id)),
            });
        }
    };

    // Call change_binding with default
    change_binding(app, manager, id, default_binding.current_binding.clone()).await
}

/// Temporarily unregister a binding while user is editing it in UI
#[tauri::command]
pub async fn suspend_binding(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
    id: String,
) -> Result<(), String> {
    let bindings = load_bindings_from_store(&app);
    
    if let Some(binding) = bindings.get(&id) {
        // Unregister but don't remove from settings
        if let Err(e) = manager.unregister_hotkey(&app) {
            log::warn!("Failed to suspend binding '{}': {}", id, e);
        }
        log::info!("🔇 Binding '{}' suspended for editing", id);
    }
    
    Ok(())
}

/// Re-register the binding after user finishes editing
#[tauri::command]
pub async fn resume_binding(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
    id: String,
) -> Result<(), String> {
    let bindings = load_bindings_from_store(&app);
    
    if let Some(binding) = bindings.get(&id) {
        if let Err(e) = manager.register_hotkey(&app, &binding.current_binding) {
            log::error!("Failed to resume binding '{}': {}", id, e);
            return Err(e);
        }
        log::info!("🔊 Binding '{}' resumed", id);
    }
    
    Ok(())
}

// ══════════════════════════════════════════════════════════════════
// NOTES
// ══════════════════════════════════════════════════════════════════
//
// Plugin-based commands:
// - Cross-platform (Windows, macOS, Linux)
// - Limited: Requires modifier + key
// - Use: Default recommendation
//
// Win32 commands (Windows-only):
// - Full control: Single key, modifier-only, double-press
// - Special keys: Media keys (Phím 173-183)
// - Use: When need advanced features
//
// ══════════════════════════════════════════════════════════════════
