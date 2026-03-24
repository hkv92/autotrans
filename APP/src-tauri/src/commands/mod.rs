pub mod settings;
pub mod license;
pub mod translation;
pub mod secure_store;
pub mod hotkey;
pub mod clipboard;
pub mod voice_to_text;

// VK Capture commands (Windows-only)
#[cfg(target_os = "windows")]
pub mod vk_capture;
