use std::collections::HashMap;

use tauri::{AppHandle, Emitter, State};

use crate::services::hotkey::{parse_shortcut, HotkeyManager};
use crate::services::settings::{self, Settings, ShortcutBinding, ACTIONS};

#[derive(serde::Serialize)]
pub struct BindingResponse {
    pub success: bool,
    pub binding: Option<ShortcutBinding>,
    pub error: Option<String>,
}

impl BindingResponse {
    fn ok(binding: ShortcutBinding) -> Self {
        Self { success: true, binding: Some(binding), error: None }
    }

    fn fail(error: impl Into<String>) -> Self {
        Self { success: false, binding: None, error: Some(error.into()) }
    }
}

/// Lay tat ca phim tat hien tai.
#[tauri::command]
pub fn get_bindings(app: AppHandle) -> HashMap<String, ShortcutBinding> {
    settings::load_bindings(&app)
}

/// Lay phim tat mac dinh.
#[tauri::command]
pub fn get_default_bindings() -> HashMap<String, ShortcutBinding> {
    Settings::default().bindings
}

/// Doi phim cua mot hanh dong. Chi dong toi hanh dong do; phim khac van giu nguyen.
#[tauri::command]
pub async fn change_binding(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
    id: String,
    binding: String,
) -> Result<BindingResponse, String> {
    Ok(apply_change(&app, &manager, &id, binding.trim()))
}

/// Dua phim cua mot hanh dong ve mac dinh.
#[tauri::command]
pub async fn reset_binding(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
    id: String,
) -> Result<BindingResponse, String> {
    let Some(default) = Settings::default().bindings.remove(&id) else {
        return Ok(BindingResponse::fail(format!("Khong co hanh dong '{}'", id)));
    };
    Ok(apply_change(&app, &manager, &id, &default.default_binding))
}

/// Tam ngat tat ca phim tat de bat to hop phim moi ma khong kich hoat chuc nang nao.
#[tauri::command]
pub async fn suspend_binding(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
) -> Result<(), String> {
    manager.suspend_all(&app);
    Ok(())
}

/// Bat lai tat ca phim tat theo cai dat da luu.
#[tauri::command]
pub async fn resume_binding(
    app: AppHandle,
    manager: State<'_, HotkeyManager>,
) -> Result<(), String> {
    manager.apply_stored(&app);
    Ok(())
}

fn apply_change(
    app: &AppHandle,
    manager: &HotkeyManager,
    id: &str,
    new_binding: &str,
) -> BindingResponse {
    if !ACTIONS.contains(&id) {
        return BindingResponse::fail(format!("Khong co hanh dong '{}'", id));
    }
    if new_binding.is_empty() {
        return BindingResponse::fail("Phim tat khong duoc de trong");
    }
    let new_shortcut = match parse_shortcut(new_binding) {
        Ok(s) => s,
        Err(e) => return BindingResponse::fail(e),
    };

    let mut bindings = settings::load_bindings(app);
    let Some(current) = bindings.get(id).cloned() else {
        return BindingResponse::fail(format!("Khong co hanh dong '{}'", id));
    };

    // Moi to hop phim chi dung cho mot hanh dong.
    let taken_by = bindings.iter().find(|(other_id, other)| {
        other_id.as_str() != id
            && parse_shortcut(&other.current_binding).is_ok_and(|s| s == new_shortcut)
    });
    if let Some((_, other)) = taken_by {
        return BindingResponse::fail(format!("Phim nay dang dung cho \"{}\"", other.name));
    }

    if let Err(e) = manager.set(app, id, Some(new_binding)) {
        log::warn!("[Hotkey] Khong doi duoc '{}' sang '{}': {}", id, new_binding, e);
        manager.apply_stored(app);
        return BindingResponse::fail(e);
    }

    let updated = ShortcutBinding { current_binding: new_binding.to_string(), ..current };
    bindings.insert(id.to_string(), updated.clone());
    if let Err(e) = settings::save_bindings(app, &bindings) {
        log::error!("[Hotkey] Khong luu duoc phim tat: {}", e);
        manager.apply_stored(app);
        return BindingResponse::fail(e);
    }

    // Bat lai cac phim da bi tam ngat luc dang chinh.
    manager.apply_stored(app);
    let _ = app.emit("binding-changed", &updated);
    log::info!("[Hotkey] '{}' doi sang '{}'", id, new_binding);

    BindingResponse::ok(updated)
}
