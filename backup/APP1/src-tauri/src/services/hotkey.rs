use tauri::{AppHandle, Emitter};
use tauri_plugin_global_shortcut::{GlobalShortcutExt, Shortcut};
use std::sync::{Arc, Mutex};
use std::collections::HashMap;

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
        let shortcut: Shortcut = shortcut_str
            .parse()
            .map_err(|e| {
                log::error!("[Hotkey] Invalid shortcut format: {}", e);
                format!("Invalid shortcut format: {}", e)
            })?;

        // Check if already registered (unregister first to avoid duplicate)
        let mut hotkeys = self.registered_hotkeys.lock().unwrap();
        if let Some(old_shortcut) = hotkeys.get(shortcut_str) {
            log::info!("[Hotkey] Unregistering existing hotkey: {}", shortcut_str);
            let _ = app.global_shortcut().unregister(old_shortcut.clone());
        }

        // Clone app handle for closure
        let app_clone = app.clone();
        let shortcut_clone = shortcut.clone();
        let shortcut_str_clone = shortcut_str.to_string();
        let shortcut_str_emit = shortcut_str.to_string(); // For emit

        // Register new hotkey with handler
        app.global_shortcut()
            .on_shortcut(shortcut.clone(), move |_app, _shortcut, _event| {
                // Emit event to frontend with ORIGINAL shortcut string (not normalized)
                log::info!("[Hotkey] *** HOTKEY PRESSED: {} ***", shortcut_str_clone);
                println!(">>> Hotkey pressed: {}", shortcut_clone);
                let _ = app_clone.emit("hotkey-pressed", shortcut_str_emit.clone());
            })
            .map_err(|e| {
                log::error!("[Hotkey] Failed to register: {}", e);
                format!("Failed to register hotkey: {}", e)
            })?;

        // Save to state
        hotkeys.insert(shortcut_str.to_string(), shortcut.clone());
        log::info!("[Hotkey] ✓ Hotkey registered successfully: {} (Total: {})", shortcut_str, hotkeys.len());

        Ok(())
    }

    /// Unregister ALL hotkeys
    pub fn unregister_hotkey(&self, app: &AppHandle) -> Result<(), String> {
        let mut hotkeys = self.registered_hotkeys.lock().unwrap();
        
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
        self.registered_hotkeys
            .lock()
            .unwrap()
            .keys()
            .next()
            .cloned()
    }

    /// Get all registered hotkeys
    pub fn get_all_hotkeys(&self) -> Vec<String> {
        self.registered_hotkeys
            .lock()
            .unwrap()
            .keys()
            .cloned()
            .collect()
    }

    /// Check if any hotkey is registered
    pub fn is_registered(&self) -> bool {
        !self.registered_hotkeys.lock().unwrap().is_empty()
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
