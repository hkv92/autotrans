pub mod settings;
pub mod license;
pub mod translation;
pub mod hotkey;
pub mod clipboard;
pub mod secure_store;
pub mod window_manager;
pub mod simple_cache;
pub mod logger;
pub mod voice_to_text;

// Win32 hotkey system - OLD implementation (manual Win32 API)
// DEPRECATED: Has message loop issue, callback not called
#[cfg(target_os = "windows")]
pub mod hotkey_win32;

// Win32 hotkey system - NEW implementation (using win-hotkeys crate)
// RECOMMENDED: Built-in message loop thread, production-ready
#[cfg(target_os = "windows")]
pub mod hotkey_winhotkeys;

// VK Capture service - Low-level keyboard hook for capturing VK codes
// Purpose: Capture media keys and special keys that JavaScript KeyboardEvent cannot detect
#[cfg(target_os = "windows")]
pub mod vk_capture;
