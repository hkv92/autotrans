use crate::services::hotkey::HotkeyManager;
use tauri::{AppHandle, State};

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
