mod commands;
mod services;

use commands::{settings, license, translation, hotkey, clipboard};
use services::hotkey::{HotkeyManager, setup_hotkey_handler};
use services::clipboard::ClipboardService;
use services::window_manager::WindowManager;
use tauri::{Manager, menu::{Menu, MenuItem}, tray::{TrayIconBuilder, TrayIconEvent}};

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
        .plugin({
            #[cfg(target_os = "macos")]
            let autostart = tauri_plugin_autostart::init(
                tauri_plugin_autostart::MacosLauncher::LaunchAgent,
                Some(vec!["--minimized"]),
            );

            #[cfg(not(target_os = "macos"))]
            let autostart = tauri_plugin_autostart::init(
                tauri_plugin_autostart::MacosLauncher::LaunchAgent, // Param ignored on non-macOS
                Some(vec!["--minimized"]),
            );

            autostart
        })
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
            // Initialize Window Manager
            let window_manager = WindowManager::new(app.handle().clone());
            app.manage(window_manager);
            log::info!("✅ Window Manager initialized");
            
            // Setup hotkey event handler (plugin-based)
            setup_hotkey_handler(&app.handle());
            
            // Setup system tray
            let quit_item = MenuItem::with_id(app, "quit", "Thoát", true, None::<&str>)?;
            let menu = Menu::with_items(app, &[&quit_item])?;
            
            let _tray = TrayIconBuilder::new()
                .icon(app.default_window_icon().unwrap().clone())
                .menu(&menu)
                .on_menu_event(|app, event| {
                    if event.id() == "quit" {
                        log::info!("🚪 Quit from tray menu");
                        app.exit(0);
                    }
                })
                .on_tray_icon_event(|tray, event| {
                    if let TrayIconEvent::Click { button, .. } = event {
                        if button == tauri::tray::MouseButton::Left {
                            let app = tray.app_handle();
                            if let Some(window) = app.get_webview_window("main") {
                                let _ = window.show();
                                let _ = window.set_focus();
                                log::info!("👁️ Main window shown from tray");
                            }
                        }
                    }
                })
                .build(app)?;
            
            // Prevent window close, hide instead
            if let Some(window) = app.get_webview_window("main") {
                let window_clone = window.clone();
                window.on_window_event(move |event| {
                    if let tauri::WindowEvent::CloseRequested { api, .. } = event {
                        api.prevent_close();
                        let _ = window_clone.hide();
                        log::info!("🙈 Main window hidden (not closed)");
                    }
                });
            }
            
            // Smart window visibility: Check if started with --minimized flag
            let args: Vec<String> = std::env::args().collect();
            let is_minimized = args.iter().any(|arg| arg == "--minimized");
            
            if let Some(window) = app.get_webview_window("main") {
                if is_minimized {
                    // Started from autostart → Keep hidden
                    log::info!("🙈 Started with --minimized flag (autostart), keeping window hidden");
                } else {
                    // Started manually → Show window
                    window.show().map_err(|e| format!("Failed to show window: {}", e))?;
                    window.set_focus().map_err(|e| format!("Failed to focus window: {}", e))?;
                    log::info!("👁️  Started normally, showing main window");
                }
            }
            
            Ok(())
        })
        .invoke_handler(tauri::generate_handler![
            // Settings
            settings::get_settings,
            settings::save_settings,
            settings::reset_settings,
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
