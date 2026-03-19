use crate::services::clipboard::{ClipboardService, keyboard};
use tauri::State;

#[tauri::command]
pub async fn get_clipboard_text(service: State<'_, ClipboardService>) -> Result<String, String> {
    service.get_text()
}

#[tauri::command]
pub async fn set_clipboard_text(
    service: State<'_, ClipboardService>,
    text: String,
) -> Result<(), String> {
    service.set_text(&text)
}

#[tauri::command]
pub async fn clear_clipboard(service: State<'_, ClipboardService>) -> Result<(), String> {
    service.clear()
}

#[tauri::command]
pub async fn simulate_paste() -> Result<(), String> {
    keyboard::paste_text()
}

#[tauri::command]
pub async fn simulate_copy() -> Result<(), String> {
    keyboard::copy_text()
}
