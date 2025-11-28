mod commands;
mod services;

use commands::{settings, license, translation, hotkey, clipboard, autostart};
use services::hotkey::{HotkeyManager, setup_hotkey_handler};
use services::clipboard::ClipboardService;

// Win32 hotkey manager (Windows-only) - NEW: Using win-hotkeys crate
#[cfg(target_os = "windows")]
use services::hotkey_winhotkeys::HotkeyService;
#[cfg(target_os = "windows")]
use services::vk_capture::VKCaptureService;
#[cfg(target_os = "windows")]
use std::sync::Mutex;

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    // Initialize logger
    env_logger::Builder::from_default_env()
        .filter_level(log::LevelFilter::Info)
        .init();
    
    log::info!("=== AutoTrans Starting ===");
    log::info!("Version: 0.1.0");
    log::info!("Built with Tauri + Rust");
    
    let mut builder = tauri::Builder::default()
        .plugin(tauri_plugin_opener::init())
        .plugin(tauri_plugin_store::Builder::new().build())
        .plugin(tauri_plugin_shell::init())
        .plugin(tauri_plugin_global_shortcut::Builder::new().build())
        .plugin(tauri_plugin_autostart::init(
            tauri_plugin_autostart::MacosLauncher::LaunchAgent,
            Some(vec!["--minimized"]),
        ))
        .manage(HotkeyManager::new())
        .manage(ClipboardService::new().expect("Failed to initialize clipboard"));
    
    // Manage Win32 hotkey service (Windows-only) - NEW: Using win-hotkeys crate
    #[cfg(target_os = "windows")]
    {
        log::info!("🪟 Windows detected - Initializing Win32 services");
        
        // Win32 hotkey service
        let hotkey_service = HotkeyService::new();
        log::info!("✅ Win32 hotkey service initialized and ready");
        log::info!("   Built-in message loop thread - no manual start needed");
        builder = builder.manage(Mutex::new(hotkey_service));
        
        // VK Capture service
        let vk_capture_service = VKCaptureService::new();
        log::info!("✅ VK capture service initialized (hook inactive)");
        log::info!("   Low-level keyboard hook for media/special keys");
        builder = builder.manage(Mutex::new(vk_capture_service));
    }
    
    builder
        .setup(|app| {
            // Setup hotkey event handler (plugin-based)
            setup_hotkey_handler(&app.handle());
            Ok(())
        })
        .invoke_handler(tauri::generate_handler![
            // Settings
            settings::get_settings,
            settings::save_settings,
            settings::reset_settings,
            // Autostart
            autostart::enable_autostart,
            autostart::disable_autostart,
            autostart::is_autostart_enabled,
            // License
            license::start_trial,
            license::get_trial_info,
            license::check_trial_active,
            license::check_trial_expired,
            license::get_remaining_minutes,
            license::update_to_pending,
            license::update_to_pro,
            license::get_hardware_info,
            license::get_hardware_id,
            license::has_trial_file,
            license::get_license_state,
            // Translation
            translation::translate_text,
            translation::detect_language,
            translation::translate_smart,
            // Hotkey (plugin-based)
            hotkey::register_hotkey,
            hotkey::unregister_hotkey,
            hotkey::get_current_hotkey,
            hotkey::is_hotkey_registered,
            // Hotkey (Win32 - Windows only)
            #[cfg(target_os = "windows")]
            hotkey::start_win32_hotkeys,
            #[cfg(target_os = "windows")]
            hotkey::stop_win32_hotkeys,
            #[cfg(target_os = "windows")]
            hotkey::register_win32_hotkey,
            #[cfg(target_os = "windows")]
            hotkey::unregister_win32_hotkey,
            #[cfg(target_os = "windows")]
            hotkey::pause_win32_hotkeys,
            #[cfg(target_os = "windows")]
            hotkey::resume_win32_hotkeys,
            #[cfg(target_os = "windows")]
            hotkey::is_win32_hotkeys_paused,
            #[cfg(target_os = "windows")]
            hotkey::get_win32_hotkey_stats,
            // VK Capture (Win32 - Windows only)
            #[cfg(target_os = "windows")]
            commands::vk_capture::start_vk_capture,
            #[cfg(target_os = "windows")]
            commands::vk_capture::stop_vk_capture,
            #[cfg(target_os = "windows")]
            commands::vk_capture::is_vk_capturing,
            // Clipboard
            clipboard::get_clipboard_text,
            clipboard::set_clipboard_text,
            clipboard::clear_clipboard,
            clipboard::simulate_paste,
            clipboard::simulate_copy,
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
