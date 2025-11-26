use tauri::{AppHandle, Emitter};
use tauri_plugin_global_shortcut::{GlobalShortcutExt, Shortcut};
use std::sync::{Arc, Mutex};

pub struct HotkeyManager {
    current_hotkey: Arc<Mutex<Option<Shortcut>>>,
}

impl HotkeyManager {
    pub fn new() -> Self {
        Self {
            current_hotkey: Arc::new(Mutex::new(None)),
        }
    }

    /// Register a global hotkey
    pub fn register_hotkey(&self, app: &AppHandle, shortcut_str: &str) -> Result<(), String> {
        log::info!("[Hotkey] Registering hotkey: {}", shortcut_str);
        
        // Parse shortcut string
        let shortcut: Shortcut = shortcut_str
            .parse()
            .map_err(|e| {
                log::error!("[Hotkey] Invalid shortcut format: {}", e);
                format!("Invalid shortcut format: {}", e)
            })?;

        // Unregister old hotkey if exists
        if let Some(old_shortcut) = self.current_hotkey.lock().unwrap().take() {
            log::info!("[Hotkey] Unregistering old hotkey: {}", old_shortcut);
            let _ = app.global_shortcut().unregister(old_shortcut);
        }

        // Clone app handle for closure
        let app_clone = app.clone();
        let shortcut_clone = shortcut.clone();
        let shortcut_str_clone = shortcut_str.to_string();

        // Register new hotkey with handler
        app.global_shortcut()
            .on_shortcut(shortcut.clone(), move |_app, _shortcut, _event| {
                // Emit event to frontend
                log::info!("[Hotkey] *** HOTKEY PRESSED: {} ***", shortcut_str_clone);
                println!(">>> Hotkey pressed: {}", shortcut_clone);
                let _ = app_clone.emit("hotkey-pressed", shortcut_clone.to_string());
            })
            .map_err(|e| {
                log::error!("[Hotkey] Failed to register: {}", e);
                format!("Failed to register hotkey: {}", e)
            })?;

        // Save to state
        *self.current_hotkey.lock().unwrap() = Some(shortcut.clone());
        log::info!("[Hotkey] ✓ Hotkey registered successfully: {}", shortcut_str);

        Ok(())
    }

    /// Unregister current hotkey
    pub fn unregister_hotkey(&self, app: &AppHandle) -> Result<(), String> {
        if let Some(shortcut) = self.current_hotkey.lock().unwrap().take() {
            app.global_shortcut()
                .unregister(shortcut)
                .map_err(|e| format!("Failed to unregister hotkey: {}", e))?;
        }
        Ok(())
    }

    /// Get current hotkey
    pub fn get_current_hotkey(&self) -> Option<String> {
        self.current_hotkey
            .lock()
            .unwrap()
            .as_ref()
            .map(|s| s.to_string())
    }

    /// Check if hotkey is registered
    pub fn is_registered(&self) -> bool {
        self.current_hotkey.lock().unwrap().is_some()
    }
}

impl Default for HotkeyManager {
    fn default() -> Self {
        Self::new()
    }
}

/// Setup hotkey event handler (called on app startup)
/// Note: In Tauri v2, hotkey handlers are attached during registration
pub fn setup_hotkey_handler(_app: &AppHandle) {
    // Handler is now attached in register_hotkey() method
    println!("Hotkey handler initialized");
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_hotkey_manager_creation() {
        let manager = HotkeyManager::new();
        assert!(!manager.is_registered());
        assert_eq!(manager.get_current_hotkey(), None);
    }
}
