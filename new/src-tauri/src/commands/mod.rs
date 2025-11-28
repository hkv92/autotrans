pub mod settings;
pub mod license;
pub mod translation;
pub mod hotkey;
pub mod clipboard;
pub mod autostart;

// VK Capture commands (Windows-only)
#[cfg(target_os = "windows")]
pub mod vk_capture;
