use std::sync::{Arc, Mutex};
use tauri::{AppHandle, Emitter, Manager, WebviewWindow};

#[derive(Debug, Clone)]
#[allow(dead_code)] // Fields accessed indirectly via methods
pub struct WindowManager {
    app_handle: AppHandle,
    main_window: Arc<Mutex<Option<WebviewWindow>>>,
    popup_window: Arc<Mutex<Option<WebviewWindow>>>,
}

#[allow(dead_code)] // Methods reserved for future use / external callers
impl WindowManager {
    pub fn new(app_handle: AppHandle) -> Self {
        log::info!("🪟 Initializing Window Manager");

        // Get reference to main window
        let main_window = app_handle.get_webview_window("main");
        let main_available = main_window.is_some();

        log::debug!("Window manager setup: main={}, popup=false", main_available);

        Self {
            app_handle,
            main_window: Arc::new(Mutex::new(main_window)),
            popup_window: Arc::new(Mutex::new(None)),
        }
    }

    /// Get the main window reference
    pub fn get_main_window(&self) -> Option<WebviewWindow> {
        match self.main_window.lock() {
            Ok(guard) => guard.clone(),
            Err(e) => {
                log::error!("Main window mutex is poisoned: {}", e);
                None
            }
        }
    }

    /// Get the popup window reference (validates window is still alive)
    pub fn get_popup_window(&self) -> Option<WebviewWindow> {
        let mut popup_guard = match self.popup_window.lock() {
            Ok(guard) => guard,
            Err(e) => {
                log::error!("Popup window mutex is poisoned: {}", e);
                return None;
            }
        };

        // Check if the window reference is still valid
        if let Some(ref window) = *popup_guard {
            // Verify the window still exists
            if window.is_closable().is_ok() {
                return Some(window.clone());
            } else {
                // Window is no longer valid, clear the reference
                log::debug!("Popup window reference is stale, clearing");
                *popup_guard = None;
            }
        }

        None
    }

    /// Check if popup window exists and is valid
    pub fn has_popup_window(&self) -> bool {
        self.get_popup_window().is_some()
    }

    /// Store the popup window reference
    pub fn set_popup_window(&self, window: WebviewWindow) {
        let mut popup_guard = match self.popup_window.lock() {
            Ok(guard) => guard,
            Err(e) => {
                log::error!("Failed to lock popup window mutex: {}", e);
                return;
            }
        };

        *popup_guard = Some(window);
        log::info!("✅ Popup window reference stored");
    }

    /// Show main window
    pub fn show_main_window(&self) -> Result<(), String> {
        if let Some(window) = self.get_main_window() {
            window.show().map_err(|e| e.to_string())?;
            window.set_focus().map_err(|e| e.to_string())?;
            log::info!("👁️  Main window shown");
            Ok(())
        } else {
            Err("Main window not found".to_string())
        }
    }

    /// Hide main window
    pub fn hide_main_window(&self) -> Result<(), String> {
        if let Some(window) = self.get_main_window() {
            window.hide().map_err(|e| e.to_string())?;
            log::info!("🙈 Main window hidden");
            Ok(())
        } else {
            Err("Main window not found".to_string())
        }
    }

    /// Show popup window
    pub fn show_popup_window(&self) -> Result<(), String> {
        if let Some(window) = self.get_popup_window() {
            window.show().map_err(|e| e.to_string())?;
            window.set_focus().map_err(|e| e.to_string())?;
            log::info!("👁️  Popup window shown");
            Ok(())
        } else {
            Err("Popup window not found".to_string())
        }
    }

    /// Hide popup window
    pub fn hide_popup_window(&self) -> Result<(), String> {
        if let Some(window) = self.get_popup_window() {
            window.hide().map_err(|e| e.to_string())?;
            log::info!("🙈 Popup window hidden");
            Ok(())
        } else {
            Err("Popup window not found".to_string())
        }
    }

    /// Emit event to main window
    pub fn emit_to_main<S: serde::Serialize + Clone>(
        &self,
        event: &str,
        payload: S,
    ) -> Result<(), String> {
        if let Some(window) = self.get_main_window() {
            window.emit(event, payload).map_err(|e| e.to_string())?;
            log::debug!("📤 Event '{}' emitted to main window", event);
            Ok(())
        } else {
            Err("Main window not found".to_string())
        }
    }

    /// Emit event to popup window
    pub fn emit_to_popup<S: serde::Serialize + Clone>(
        &self,
        event: &str,
        payload: S,
    ) -> Result<(), String> {
        if let Some(window) = self.get_popup_window() {
            window.emit(event, payload).map_err(|e| e.to_string())?;
            log::debug!("📤 Event '{}' emitted to popup window", event);
            Ok(())
        } else {
            Err("Popup window not found".to_string())
        }
    }

    /// Emit event to all windows
    pub fn emit_to_all<S: serde::Serialize + Clone>(
        &self,
        event: &str,
        payload: S,
    ) -> Result<(), String> {
        self.app_handle
            .emit(event, payload)
            .map_err(|e| e.to_string())?;
        log::debug!("📤 Event '{}' emitted to all windows", event);
        Ok(())
    }
}
