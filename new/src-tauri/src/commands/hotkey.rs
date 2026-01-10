use crate::services::hotkey::HotkeyManager;
use tauri::{AppHandle, State, Emitter};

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
