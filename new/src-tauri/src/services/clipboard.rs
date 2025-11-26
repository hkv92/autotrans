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

#[cfg(target_os = "windows")]
pub mod keyboard {
    /// Simulate Ctrl+V paste on Windows
    /// Note: For full implementation, use enigo or similar crate
    /// For now, we'll just return Ok and let frontend handle paste
    pub fn paste_text() -> Result<(), String> {
        Ok(())
    }

    /// Simulate Ctrl+C copy on Windows
    pub fn copy_text() -> Result<(), String> {
        Ok(())
    }
}

#[cfg(not(target_os = "windows"))]
pub mod keyboard {
    pub fn paste_text() -> Result<(), String> {
        Ok(())
    }

    pub fn copy_text() -> Result<(), String> {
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
