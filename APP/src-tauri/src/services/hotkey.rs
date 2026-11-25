use std::collections::HashMap;
use std::sync::Mutex;

use tauri::AppHandle;
use tauri_plugin_global_shortcut::{GlobalShortcutExt, Shortcut, ShortcutState};

use crate::services::settings::{self, ACTIONS};
use crate::services::workflow;

/// Giu phim tat dang dang ky cua tung hanh dong (id hanh dong -> phim).
/// Moi thao tac chi dong toi mot hanh dong, nen doi phim nay khong lam mat phim kia.
#[derive(Default)]
pub struct HotkeyManager {
    registered: Mutex<HashMap<String, Shortcut>>,
}

/// Chuyen chuoi dang "Ctrl+Shift+R" thanh phim tat cua Tauri.
pub fn parse_shortcut(text: &str) -> Result<Shortcut, String> {
    text.trim()
        .parse::<Shortcut>()
        .map_err(|e| format!("Phim tat '{}' khong hop le: {}", text, e))
}

impl HotkeyManager {
    /// Dang ky phim cua moi hanh dong theo cai dat da luu (hoac mac dinh).
    /// Phim nao loi chi bi ghi log, khong chan cac phim con lai.
    pub fn apply_stored(&self, app: &AppHandle) {
        let bindings = settings::load_bindings(app);
        for action in ACTIONS {
            let Some(binding) = bindings.get(action) else { continue };
            match self.set(app, action, Some(&binding.current_binding)) {
                Ok(()) => log::info!("[Hotkey] {} = {}", action, binding.current_binding),
                Err(e) => log::error!(
                    "[Hotkey] Khong dang ky duoc '{}' ({}): {}",
                    action,
                    binding.current_binding,
                    e
                ),
            }
        }
    }

    /// Tam ngat tat ca phim tat (khi nguoi dung dang bam to hop phim moi trong cai dat).
    pub fn suspend_all(&self, app: &AppHandle) {
        for action in ACTIONS {
            if let Err(e) = self.set(app, action, None) {
                log::warn!("[Hotkey] Khong tam ngat duoc '{}': {}", action, e);
            }
        }
    }

    /// Gan phim cho mot hanh dong. `None` = go phim cua hanh dong do.
    /// Neu dang ky phim moi that bai thi hanh dong tro thanh chua co phim; nguoi goi tu khoi phuc.
    pub fn set(&self, app: &AppHandle, action: &str, shortcut: Option<&str>) -> Result<(), String> {
        let new = shortcut.map(parse_shortcut).transpose()?;
        let mut registered = self
            .registered
            .lock()
            .map_err(|e| format!("Hotkey lock poisoned: {}", e))?;

        if let Some(old) = registered.remove(action) {
            if Some(old) == new {
                registered.insert(action.to_string(), old);
                return Ok(());
            }
            if let Err(e) = app.global_shortcut().unregister(old) {
                log::warn!("[Hotkey] Go phim cu cua '{}' loi: {}", action, e);
            }
        }

        let Some(new) = new else { return Ok(()) };
        let action_id = action.to_string();
        app.global_shortcut()
            .on_shortcut(new, move |app, _shortcut, event| {
                workflow::on_hotkey(app, &action_id, event.state == ShortcutState::Pressed);
            })
            .map_err(|e| format!("Khong dang ky duoc phim tat: {}", e))?;

        registered.insert(action.to_string(), new);
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn parses_default_bindings() {
        for text in ["Ctrl+Space", "Shift+Space", "Ctrl+Shift+Space"] {
            assert!(parse_shortcut(text).is_ok(), "{} phai hop le", text);
        }
    }

    #[test]
    fn rejects_garbage() {
        assert!(parse_shortcut("").is_err());
        assert!(parse_shortcut("Ctrl+").is_err());
    }
}
