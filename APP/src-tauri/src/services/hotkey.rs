use serde::Serialize;
use std::collections::HashMap;
use std::sync::{Arc, Mutex};
use tauri::{AppHandle, Emitter};
use tauri_plugin_global_shortcut::{GlobalShortcutExt, Shortcut, ShortcutState};

/// Event payload sent to frontend with shortcut and press state
#[derive(Debug, Clone, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct HotkeyEvent {
    pub shortcut: String,
    pub is_pressed: bool,
}

pub struct HotkeyManager {
    /// Map of shortcut string -> Shortcut for multiple hotkeys
    registered_hotkeys: Arc<Mutex<HashMap<String, Shortcut>>>,
}

impl HotkeyManager {
    pub fn new() -> Self {
        Self {
            registered_hotkeys: Arc::new(Mutex::new(HashMap::new())),
        }
    }

    /// Register a global hotkey (supports multiple hotkeys)
    pub fn register_hotkey(&self, app: &AppHandle, shortcut_str: &str) -> Result<(), String> {
        log::info!("[Hotkey] Registering hotkey: {}", shortcut_str);

        // Parse shortcut string
        let shortcut: Shortcut = shortcut_str.parse().map_err(|e| {
            log::error!("[Hotkey] Invalid shortcut format: {}", e);
            format!("Invalid shortcut format: {}", e)
        })?;

        // Check if already registered (unregister first to avoid duplicate)
        let mut hotkeys = self
            .registered_hotkeys
            .lock()
            .map_err(|e| format!("Hotkey lock poisoned: {}", e))?;
        if let Some(old_shortcut) = hotkeys.get(shortcut_str) {
            log::info!("[Hotkey] Unregistering existing hotkey: {}", shortcut_str);
            let _ = app.global_shortcut().unregister(old_shortcut.clone());
        }

        // Clone app handle for closure
        let app_clone = app.clone();
        let _shortcut_clone = shortcut.clone();
        let shortcut_str_clone = shortcut_str.to_string();
        let shortcut_str_emit = shortcut_str.to_string(); // For emit

        // Register new hotkey with handler
        app.global_shortcut()
            .on_shortcut(shortcut.clone(), move |_app, _shortcut, event| {
                // Detect keydown vs keyup using event.state (like Handy project)
                let is_pressed = event.state == ShortcutState::Pressed;

                log::info!(
                    "[Hotkey] *** HOTKEY {}: {} ***",
                    if is_pressed { "PRESSED" } else { "RELEASED" },
                    shortcut_str_clone
                );

                // Emit event to frontend with shortcut AND is_pressed flag
                let payload = HotkeyEvent {
                    shortcut: shortcut_str_emit.clone(),
                    is_pressed,
                };
                let _ = app_clone.emit("hotkey-pressed", payload);
            })
            .map_err(|e| {
                log::error!("[Hotkey] Failed to register: {}", e);
                format!("Failed to register hotkey: {}", e)
            })?;

        // Save to state
        hotkeys.insert(shortcut_str.to_string(), shortcut.clone());
        log::info!(
            "[Hotkey] ✓ Hotkey registered successfully: {} (Total: {})",
            shortcut_str,
            hotkeys.len()
        );

        Ok(())
    }

    /// Unregister ALL hotkeys
    pub fn unregister_hotkey(&self, app: &AppHandle) -> Result<(), String> {
        let mut hotkeys = self
            .registered_hotkeys
            .lock()
            .map_err(|e| format!("Hotkey lock poisoned: {}", e))?;

        if hotkeys.is_empty() {
            log::info!("[Hotkey] No hotkeys to unregister");
            return Ok(());
        }

        log::info!("[Hotkey] Unregistering {} hotkey(s)", hotkeys.len());
        for (key, shortcut) in hotkeys.iter() {
            log::info!("[Hotkey] Unregistering: {}", key);
            let _ = app.global_shortcut().unregister(shortcut.clone());
        }

        hotkeys.clear();
        log::info!("[Hotkey] ✓ All hotkeys unregistered");
        Ok(())
    }

    /// Get current hotkey (returns first one for backwards compatibility)
    pub fn get_current_hotkey(&self) -> Option<String> {
        self.registered_hotkeys.lock().ok()?.keys().next().cloned()
    }

    /// Get all registered hotkeys
    #[allow(dead_code)]
    pub fn get_all_hotkeys(&self) -> Vec<String> {
        self.registered_hotkeys
            .lock()
            .map(|hotkeys| hotkeys.keys().cloned().collect())
            .unwrap_or_default()
    }

    /// Check if any hotkey is registered
    pub fn is_registered(&self) -> bool {
        self.registered_hotkeys
            .lock()
            .map(|hotkeys| !hotkeys.is_empty())
            .unwrap_or(false)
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
