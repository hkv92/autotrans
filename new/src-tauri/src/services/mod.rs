pub mod settings;
pub mod license;
pub mod translation;
pub mod hotkey;
pub mod clipboard;

// Win32 hotkey system (Windows-only, Phase 1-5 implementation)
#[cfg(target_os = "windows")]
pub mod hotkey_win32;
