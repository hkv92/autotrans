/// VK Capture Tauri Commands
/// 
/// Purpose: Expose VK capture service to frontend via Tauri IPC
/// 
/// Commands:
/// - start_vk_capture: Start low-level keyboard hook
/// - stop_vk_capture: Stop hook
/// - is_vk_capturing: Check capture status
/// 
/// Events emitted:
/// - "vk-key-captured": {vk_code, key_name, readable_name, timestamp}

use crate::services::vk_capture::VKCaptureService;
use tauri::{AppHandle, State};
use std::sync::Mutex;

/// Start VK capture
/// 
/// Installs low-level keyboard hook to capture all VK codes.
/// Emits "vk-key-captured" events when keys are pressed.
/// 
/// Returns error if:
/// - Hook already active
/// - Hook setup fails (rare, usually permission issues)
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn start_vk_capture(
    app: AppHandle,
    service: State<'_, Mutex<VKCaptureService>>,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: start_vk_capture");
    
    let service = service.inner().lock()
        .map_err(|e| format!("Failed to lock service: {}", e))?;
    
    service.start_capture(app)?;
    
    log::info!("✅ COMMAND: VK capture started");
    Ok(())
}

/// Stop VK capture
/// 
/// Uninstalls low-level keyboard hook.
/// Safe to call even if not capturing.
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn stop_vk_capture(
    service: State<'_, Mutex<VKCaptureService>>,
) -> Result<(), String> {
    log::info!("🎯 COMMAND: stop_vk_capture");
    
    let service = service.inner().lock()
        .map_err(|e| format!("Failed to lock service: {}", e))?;
    
    service.stop_capture()?;
    
    log::info!("✅ COMMAND: VK capture stopped");
    Ok(())
}

/// Check if VK capture is active
/// 
/// Returns true if hook is currently installed and capturing.
#[cfg(target_os = "windows")]
#[tauri::command]
pub async fn is_vk_capturing(
    service: State<'_, Mutex<VKCaptureService>>,
) -> Result<bool, String> {
    let service = service.inner().lock()
        .map_err(|e| format!("Failed to lock service: {}", e))?;
    
    let is_capturing = service.is_capturing();
    
    log::debug!("🎯 COMMAND: is_vk_capturing = {}", is_capturing);
    Ok(is_capturing)
}

// ══════════════════════════════════════════════════════════════════
// NOTES
// ══════════════════════════════════════════════════════════════════
//
// Usage in frontend:
//
// ```typescript
// import { invoke } from "@tauri-apps/api/core";
// import { listen } from "@tauri-apps/api/event";
//
// // Start capturing
// await invoke("start_vk_capture");
//
// // Listen for VK events
// const unlisten = await listen("vk-key-captured", (event) => {
//   const { vk_code, key_name, readable_name } = event.payload;
//   console.log(`Captured: ${key_name} (${readable_name})`);
// });
//
// // Stop capturing
// await invoke("stop_vk_capture");
//
// // Cleanup listener
// unlisten();
// ```
//
// Event payload example:
// {
//   "vk_code": 173,
//   "key_name": "Phím 173",
//   "readable_name": "Volume Mute",
//   "timestamp": 1701234567890
// }
//
// ══════════════════════════════════════════════════════════════════
