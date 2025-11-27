use crate::services::hotkey::HotkeyManager;
use tauri::{AppHandle, State};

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
use crate::services::hotkey_win32::{SmartHotkeyManager, ManagerStats};
#[cfg(target_os = "windows")]
use std::sync::Mutex;

/// Start Win32 hotkey manager (install hook)
/// 
/// MUST be called BEFORE registering hotkeys
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn start_win32_hotkeys(
    manager: State<'_, Mutex<SmartHotkeyManager>>,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: start_win32_hotkeys");
    
    let mut manager = manager.inner().lock().map_err(|e| format!("Failed to lock manager: {}", e))?;
    manager.start()?;
    
    log::info!("✅ COMMAND: Win32 hotkey manager started (hook installed)");
    Ok(())
}

/// Stop Win32 hotkey manager (unhook)
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn stop_win32_hotkeys(
    manager: State<'_, Mutex<SmartHotkeyManager>>,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: stop_win32_hotkeys");
    
    let mut manager = manager.inner().lock().map_err(|e| format!("Failed to lock manager: {}", e))?;
    manager.stop()?;
    
    log::info!("✅ COMMAND: Win32 hotkey manager stopped (hook removed)");
    Ok(())
}

/// Register Win32 hotkey với SmartHotkeyManager
/// 
/// Supports:
/// - Single keys: "F5", "Space", "A"
/// - Combinations: "Ctrl+T", "Shift+F5"
/// - Double-press: "Double Space", "Double F5"
/// - Special keys: "Phím 173", "Phím 174" (media keys)
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn register_win32_hotkey(
    manager: State<'_, Mutex<SmartHotkeyManager>>,
    name: String,
    shortcut: String,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: register_win32_hotkey('{}', '{}')", name, shortcut);
    
    let manager = manager.inner().lock().map_err(|e| format!("Failed to lock manager: {}", e))?;
    manager.register(&name, &shortcut)?;
    
    log::info!("✅ COMMAND: Win32 hotkey '{}' registered", name);
    Ok(())
}

/// Unregister Win32 hotkey
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn unregister_win32_hotkey(
    manager: State<'_, Mutex<SmartHotkeyManager>>,
    name: String,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: unregister_win32_hotkey('{}')", name);
    
    let manager = manager.inner().lock().map_err(|e| format!("Failed to lock manager: {}", e))?;
    manager.unregister(&name)?;
    
    log::info!("✅ COMMAND: Win32 hotkey '{}' unregistered", name);
    Ok(())
}

/// Pause Win32 hotkey matching
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn pause_win32_hotkeys(
    manager: State<'_, Mutex<SmartHotkeyManager>>,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: pause_win32_hotkeys");
    
    let manager = manager.inner().lock().map_err(|e| format!("Failed to lock manager: {}", e))?;
    manager.pause();
    
    log::info!("✅ COMMAND: Win32 hotkeys paused");
    Ok(())
}

/// Resume Win32 hotkey matching
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn resume_win32_hotkeys(
    manager: State<'_, Mutex<SmartHotkeyManager>>,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: resume_win32_hotkeys");
    
    let manager = manager.inner().lock().map_err(|e| format!("Failed to lock manager: {}", e))?;
    manager.resume();
    
    log::info!("✅ COMMAND: Win32 hotkeys resumed");
    Ok(())
}

/// Check if Win32 hotkeys are paused
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn is_win32_hotkeys_paused(
    manager: State<'_, Mutex<SmartHotkeyManager>>,
) -> Result<bool, String> {
    let manager = manager.inner().lock().map_err(|e| format!("Failed to lock manager: {}", e))?;
    Ok(manager.is_paused())
}

/// Get Win32 hotkey statistics
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn get_win32_hotkey_stats(
    manager: State<'_, Mutex<SmartHotkeyManager>>,
) -> Result<ManagerStats, String> {
    let manager = manager.inner().lock().map_err(|e| format!("Failed to lock manager: {}", e))?;
    Ok(manager.get_stats())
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
