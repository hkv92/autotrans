use arboard::Clipboard;
use std::sync::Mutex;

pub struct ClipboardService {
    clipboard: Mutex<Clipboard>,
}

impl ClipboardService {
    pub fn new() -> Result<Self, String> {
        let clipboard =
            Clipboard::new().map_err(|e| format!("Failed to initialize clipboard: {}", e))?;

        Ok(Self {
            clipboard: Mutex::new(clipboard),
        })
    }

    /// Get text from clipboard
    pub fn get_text(&self) -> Result<String, String> {
        use std::time::SystemTime;

        let start_time = SystemTime::now();
        log::info!("╔═══════════════════════════════════════════════════════════════");
        log::info!("║ [CLIPBOARD READ] 📋 Starting clipboard read operation");
        log::info!("╚═══════════════════════════════════════════════════════════════");

        let result = self
            .clipboard
            .lock()
            .map_err(|e| format!("Clipboard lock poisoned: {}", e))
            .and_then(|mut clipboard| {
                clipboard.get_text().map_err(|e| {
                    let elapsed = start_time
                        .elapsed()
                        .unwrap_or(std::time::Duration::from_secs(0));
                    log::error!("╔═══════════════════════════════════════════════════════════════");
                    log::error!("║ [CLIPBOARD READ] ❌ FAILED");
                    log::error!("║ [CLIPBOARD READ] Error: {}", e);
                    log::error!("║ [CLIPBOARD READ] Time: {:?}", elapsed);
                    log::error!("╚═══════════════════════════════════════════════════════════════");
                    format!("Failed to get clipboard text: {}", e)
                })
            });

        if let Ok(ref text) = result {
            let elapsed = start_time
                .elapsed()
                .unwrap_or(std::time::Duration::from_secs(0));
            // Safe UTF-8 substring: use chars().take() instead of slicing
            let preview = text.chars().take(50).collect::<String>();
            log::info!("╔═══════════════════════════════════════════════════════════════");
            log::info!("║ [CLIPBOARD READ] ✅ SUCCESS");
            log::info!("║ [CLIPBOARD READ] Length: {} characters", text.len());
            log::info!("║ [CLIPBOARD READ] Preview: {:?}", preview);
            log::info!("║ [CLIPBOARD READ] Time: {:?}", elapsed);
            log::info!("╚═══════════════════════════════════════════════════════════════");
        }
        result
    }

    /// Set text to clipboard
    pub fn set_text(&self, text: &str) -> Result<(), String> {
        self.clipboard
            .lock()
            .map_err(|e| format!("Clipboard lock poisoned: {}", e))?
            .set_text(text)
            .map_err(|e| format!("Failed to set clipboard text: {}", e))
    }

    /// Clear clipboard
    pub fn clear(&self) -> Result<(), String> {
        self.clipboard
            .lock()
            .map_err(|e| format!("Clipboard lock poisoned: {}", e))?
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
    use enigo::{Direction, Enigo, Key, Keyboard, Settings};
    use std::thread;
    use std::time::Duration;

    #[cfg(target_os = "windows")]
    use windows::Win32::UI::Input::KeyboardAndMouse::{
        keybd_event, GetAsyncKeyState, KEYBD_EVENT_FLAGS, KEYEVENTF_KEYUP,
    };

    #[cfg(target_os = "windows")]
    use windows::Win32::System::DataExchange::GetClipboardSequenceNumber;

    #[cfg(target_os = "windows")]
    use windows::Win32::UI::WindowsAndMessaging::GetForegroundWindow;

    // Virtual key codes (same as 11old C#)
    #[cfg(target_os = "windows")]
    const VK_CONTROL: u8 = 0x11;
    #[cfg(target_os = "windows")]
    const VK_SHIFT: u8 = 0x10;
    #[cfg(target_os = "windows")]
    const VK_MENU: u8 = 0x12; // Alt
    #[cfg(target_os = "windows")]
    const VK_LWIN: u8 = 0x5B;
    #[cfg(target_os = "windows")]
    const VK_RWIN: u8 = 0x5C;
    #[cfg(target_os = "windows")]
    const VK_C: u8 = 0x43;

    /// Poll modifier keys until user releases them (or timeout).
    /// Needed because hotkey (e.g. Ctrl+Shift+R) fires while user still
    /// physically holds Ctrl+Shift, which would turn simulated Ctrl+C
    /// into Ctrl+Shift+C (DevTools / Command Palette).
    #[cfg(target_os = "windows")]
    fn wait_for_modifiers_release(max_ms: u64) {
        use std::time::Instant;
        let start = Instant::now();
        let poll_interval = Duration::from_millis(15);

        loop {
            let shift_down = unsafe { GetAsyncKeyState(VK_SHIFT as i32) as u16 & 0x8000 != 0 };
            let alt_down = unsafe { GetAsyncKeyState(VK_MENU as i32) as u16 & 0x8000 != 0 };
            let lwin_down = unsafe { GetAsyncKeyState(VK_LWIN as i32) as u16 & 0x8000 != 0 };
            let rwin_down = unsafe { GetAsyncKeyState(VK_RWIN as i32) as u16 & 0x8000 != 0 };

            if !shift_down && !alt_down && !lwin_down && !rwin_down {
                log::info!("[COPY] All extra modifiers released");
                return;
            }

            if start.elapsed() >= Duration::from_millis(max_ms) {
                log::warn!(
                    "[COPY] ⚠️  Modifier release timeout (shift={} alt={} lwin={} rwin={}) — forcing release",
                    shift_down,
                    alt_down,
                    lwin_down,
                    rwin_down
                );
                // Force-release stuck modifiers so Ctrl+C is clean
                unsafe {
                    if shift_down {
                        keybd_event(VK_SHIFT, 0, KEYEVENTF_KEYUP, 0);
                    }
                    if alt_down {
                        keybd_event(VK_MENU, 0, KEYEVENTF_KEYUP, 0);
                    }
                    if lwin_down {
                        keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, 0);
                    }
                    if rwin_down {
                        keybd_event(VK_RWIN, 0, KEYEVENTF_KEYUP, 0);
                    }
                }
                return;
            }

            thread::sleep(poll_interval);
        }
    }

    /// Simulate Ctrl+V paste
    /// Works on Windows, macOS, and Linux
    pub fn paste_text() -> Result<(), String> {
        log::info!("[Keyboard] 🚀 Starting Ctrl+V simulation...");

        // Longer delay to ensure clipboard is ready and app has focus
        thread::sleep(Duration::from_millis(150));

        let mut enigo = Enigo::new(&Settings::default()).map_err(|e| {
            log::error!("[Keyboard] ❌ Failed to initialize Enigo: {}", e);
            format!("Failed to initialize Enigo: {}", e)
        })?;

        log::info!("[Keyboard] Step 1: Pressing Ctrl key...");
        // Press Ctrl
        enigo.key(Key::Control, Direction::Press).map_err(|e| {
            log::error!("[Keyboard] ❌ Failed to press Ctrl: {}", e);
            format!("Failed to press Ctrl: {}", e)
        })?;

        // Longer delay between key presses for Windows
        thread::sleep(Duration::from_millis(50));

        log::info!("[Keyboard] Step 2: Pressing V key...");
        // Press and release V
        enigo
            .key(Key::Unicode('v'), Direction::Click)
            .map_err(|e| {
                log::error!("[Keyboard] ❌ Failed to press V: {}", e);
                format!("Failed to press V: {}", e)
            })?;

        // Longer delay before releasing Ctrl
        thread::sleep(Duration::from_millis(50));

        log::info!("[Keyboard] Step 3: Releasing Ctrl key...");
        // Release Ctrl
        enigo.key(Key::Control, Direction::Release).map_err(|e| {
            log::error!("[Keyboard] ❌ Failed to release Ctrl: {}", e);
            format!("Failed to release Ctrl: {}", e)
        })?;

        // Final delay to ensure paste completes
        thread::sleep(Duration::from_millis(50));

        log::info!("[Keyboard] ✅ Ctrl+V simulation completed successfully!");
        Ok(())
    }

    /// Simulate Ctrl+C copy using Windows keybd_event API (Same as 11old C#)
    /// This sends keystrokes to the FOREGROUND WINDOW
    #[cfg(target_os = "windows")]
    pub fn copy_text() -> Result<(), String> {
        use std::thread;
        use std::time::{Duration, SystemTime};

        let start_time = SystemTime::now();

        // Get foreground window info
        let fg_window = unsafe { GetForegroundWindow() };

        // Get window title
        let mut title = vec![0u16; 256];
        let title_len = unsafe {
            use windows::Win32::UI::WindowsAndMessaging::GetWindowTextW;
            GetWindowTextW(fg_window, &mut title)
        };
        let window_title = String::from_utf16_lossy(&title[..title_len as usize]);

        log::info!("╔═══════════════════════════════════════════════════════════════");
        log::info!("║ [COPY] 🚀 Starting Ctrl+C with keybd_event (11old style)");
        log::info!("║ [COPY] Thread: {:?}", thread::current().id());
        log::info!("║ [COPY] Foreground Window HWND: {:?}", fg_window);
        log::info!("║ [COPY] Foreground Window Title: '{}'", window_title);
        log::info!("╚═══════════════════════════════════════════════════════════════");

        // Capture clipboard sequence number BEFORE copy so we can detect
        // whether Ctrl+C actually changed the clipboard.
        let seq_before = unsafe { GetClipboardSequenceNumber() };
        log::info!("[COPY] Clipboard sequence before: {}", seq_before);

        // CRITICAL: hotkey (e.g. Ctrl+Shift+R) fires while user still holds
        // Shift / Alt / Win. If we send Ctrl+C now, OS sees Ctrl+Shift+C
        // (DevTools / Command Palette) — copy fails silently.
        // Wait for user to physically release extra modifiers (max 250ms).
        wait_for_modifiers_release(250);

        // Tiny settle delay so the OS registers the modifier release
        // before we re-press Ctrl.
        thread::sleep(Duration::from_millis(20));

        unsafe {
            // Press Ctrl+C (same as 11old C#)
            log::info!("[COPY] Pressing Ctrl+C...");
            keybd_event(VK_CONTROL, 0, KEYBD_EVENT_FLAGS(0), 0);
            keybd_event(VK_C, 0, KEYBD_EVENT_FLAGS(0), 0);

            // Release C then Ctrl (same as 11old C#)
            keybd_event(VK_C, 0, KEYEVENTF_KEYUP, 0);
            keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, 0);
            log::info!("[COPY] ✅ Ctrl+C sent successfully");
        }

        let elapsed = start_time.elapsed().unwrap_or(Duration::from_secs(0));
        log::info!("╔═══════════════════════════════════════════════════════════════");
        log::info!("║ [COPY] ✅ keybd_event Ctrl+C completed!");
        log::info!("║ [COPY] Total time: {:?}", elapsed);
        log::info!("╚═══════════════════════════════════════════════════════════════");

        // Wait up to 200ms for clipboard sequence number to change.
        // Polling is faster than a fixed sleep when the app responds quickly,
        // and safer when the app is slow.
        let mut seq_after = seq_before;
        for _ in 0..20 {
            thread::sleep(Duration::from_millis(10));
            seq_after = unsafe { GetClipboardSequenceNumber() };
            if seq_after != seq_before {
                break;
            }
        }

        if seq_after == seq_before {
            log::error!("╔═══════════════════════════════════════════════════════════════");
            log::error!("║ [COPY] ❌ Clipboard sequence DID NOT change!");
            log::error!("║ [COPY] before={} after={}", seq_before, seq_after);
            log::error!("║ [COPY] Likely no text selected, or Ctrl+C was intercepted");
            log::error!("╚═══════════════════════════════════════════════════════════════");
            return Err("Clipboard did not change after Ctrl+C (no selection?)".to_string());
        }

        log::info!(
            "[COPY] ✅ Clipboard sequence changed: {} -> {}",
            seq_before,
            seq_after
        );

        // Read back to verify and log preview
        match arboard::Clipboard::new() {
            Ok(mut clipboard) => match clipboard.get_text() {
                Ok(text) => {
                    let preview: String = text.chars().take(100).collect();
                    log::info!("╔═══════════════════════════════════════════════════════════════");
                    log::info!("║ [COPY] ✅ Clipboard text captured");
                    log::info!("║ [COPY] Length: {} chars", text.chars().count());
                    log::info!("║ [COPY] Preview: {:?}", preview);
                    log::info!("╚═══════════════════════════════════════════════════════════════");
                }
                Err(e) => {
                    log::warn!("[COPY] Sequence changed but get_text failed: {}", e);
                }
            },
            Err(e) => {
                log::warn!("[COPY] Cannot create clipboard instance: {}", e);
            }
        }

        Ok(())
    }

    /// Fallback for non-Windows platforms (use enigo)
    #[cfg(not(target_os = "windows"))]
    pub fn copy_text() -> Result<(), String> {
        log::info!("[Keyboard] Simulating Ctrl+C copy with enigo (non-Windows)...");

        thread::sleep(Duration::from_millis(50));

        let mut enigo = Enigo::new(&Settings::default())
            .map_err(|e| format!("Failed to initialize Enigo: {}", e))?;

        enigo
            .key(Key::Control, Direction::Press)
            .map_err(|e| format!("Failed to press Ctrl: {}", e))?;

        thread::sleep(Duration::from_millis(10));

        enigo
            .key(Key::Unicode('c'), Direction::Click)
            .map_err(|e| format!("Failed to press C: {}", e))?;

        thread::sleep(Duration::from_millis(10));

        enigo
            .key(Key::Control, Direction::Release)
            .map_err(|e| format!("Failed to release Ctrl: {}", e))?;

        log::info!("[Keyboard] ✓ Ctrl+C simulated successfully with enigo");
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
