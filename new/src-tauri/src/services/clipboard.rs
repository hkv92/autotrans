use arboard::Clipboard;
use std::sync::Mutex;

pub struct ClipboardService {
    clipboard: Mutex<Clipboard>,
}

impl ClipboardService {
    pub fn new() -> Result<Self, String> {
        let clipboard = Clipboard::new()
            .map_err(|e| format!("Failed to initialize clipboard: {}", e))?;

        Ok(Self {
            clipboard: Mutex::new(clipboard),
        })
    }

    /// Get text from clipboard
    pub fn get_text(&self) -> Result<String, String> {
        log::info!("[Clipboard] Reading clipboard...");
        let result = self.clipboard
            .lock()
            .unwrap()
            .get_text()
            .map_err(|e| {
                log::error!("[Clipboard] Failed to read: {}", e);
                format!("Failed to get clipboard text: {}", e)
            });
        
        if let Ok(ref text) = result {
            log::info!("[Clipboard] ✓ Read {} characters", text.len());
        }
        result
    }

    /// Set text to clipboard
    pub fn set_text(&self, text: &str) -> Result<(), String> {
        self.clipboard
            .lock()
            .unwrap()
            .set_text(text)
            .map_err(|e| format!("Failed to set clipboard text: {}", e))
    }

    /// Clear clipboard
    pub fn clear(&self) -> Result<(), String> {
        self.clipboard
            .lock()
            .unwrap()
            .clear()
            .map_err(|e| format!("Failed to clear clipboard: {}", e))
    }
}

impl Default for ClipboardService {
    fn default() -> Self {
        Self::new().expect("Failed to create ClipboardService")
    }
}

pub mod keyboard {
    use enigo::{Enigo, Key, Keyboard, Settings, Direction};
    use std::thread;
    use std::time::Duration;

    /// Simulate Ctrl+V paste
    /// Works on Windows, macOS, and Linux
    pub fn paste_text() -> Result<(), String> {
        log::info!("[Keyboard] 🚀 Starting Ctrl+V simulation...");
        
        // Longer delay to ensure clipboard is ready and app has focus
        thread::sleep(Duration::from_millis(150));
        
        let mut enigo = Enigo::new(&Settings::default())
            .map_err(|e| {
                log::error!("[Keyboard] ❌ Failed to initialize Enigo: {}", e);
                format!("Failed to initialize Enigo: {}", e)
            })?;
        
        log::info!("[Keyboard] Step 1: Pressing Ctrl key...");
        // Press Ctrl
        enigo.key(Key::Control, Direction::Press)
            .map_err(|e| {
                log::error!("[Keyboard] ❌ Failed to press Ctrl: {}", e);
                format!("Failed to press Ctrl: {}", e)
            })?;
        
        // Longer delay between key presses for Windows
        thread::sleep(Duration::from_millis(50));
        
        log::info!("[Keyboard] Step 2: Pressing V key...");
        // Press and release V
        enigo.key(Key::Unicode('v'), Direction::Click)
            .map_err(|e| {
                log::error!("[Keyboard] ❌ Failed to press V: {}", e);
                format!("Failed to press V: {}", e)
            })?;
        
        // Longer delay before releasing Ctrl
        thread::sleep(Duration::from_millis(50));
        
        log::info!("[Keyboard] Step 3: Releasing Ctrl key...");
        // Release Ctrl
        enigo.key(Key::Control, Direction::Release)
            .map_err(|e| {
                log::error!("[Keyboard] ❌ Failed to release Ctrl: {}", e);
                format!("Failed to release Ctrl: {}", e)
            })?;
        
        // Final delay to ensure paste completes
        thread::sleep(Duration::from_millis(50));
        
        log::info!("[Keyboard] ✅ Ctrl+V simulation completed successfully!");
        Ok(())
    }

    /// Simulate Ctrl+C copy
    /// Works on Windows, macOS, and Linux
    pub fn copy_text() -> Result<(), String> {
        log::info!("[Keyboard] Simulating Ctrl+C copy...");
        
        thread::sleep(Duration::from_millis(50));
        
        let mut enigo = Enigo::new(&Settings::default())
            .map_err(|e| format!("Failed to initialize Enigo: {}", e))?;
        
        enigo.key(Key::Control, Direction::Press)
            .map_err(|e| format!("Failed to press Ctrl: {}", e))?;
        
        thread::sleep(Duration::from_millis(10));
        
        enigo.key(Key::Unicode('c'), Direction::Click)
            .map_err(|e| format!("Failed to press C: {}", e))?;
        
        thread::sleep(Duration::from_millis(10));
        
        enigo.key(Key::Control, Direction::Release)
            .map_err(|e| format!("Failed to release Ctrl: {}", e))?;
        
        log::info!("[Keyboard] ✓ Ctrl+C simulated successfully");
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_clipboard_set_get() {
        let service = ClipboardService::new().unwrap();

        let test_text = "Hello from AutoTrans!";
        service.set_text(test_text).unwrap();

        let retrieved = service.get_text().unwrap();
        assert_eq!(retrieved, test_text);
    }

    #[test]
    fn test_clipboard_clear() {
        let service = ClipboardService::new().unwrap();

        service.set_text("Test").unwrap();
        service.clear().unwrap();

        // After clear, clipboard should be empty or fail to get
        let result = service.get_text();
        // Some systems return empty string, some return error
        assert!(result.is_err() || result.unwrap().is_empty());
    }
}
