mod commands;
mod services;
mod error;

use commands::{settings, license, translation, hotkey, clipboard, secure_store};
use services::hotkey::{HotkeyManager, setup_hotkey_handler};
use services::clipboard::ClipboardService;
use services::window_manager::WindowManager;
use tauri::{Manager, menu::{Menu, MenuItem}, tray::{TrayIconBuilder, TrayIconEvent}};
use tauri_plugin_store::StoreExt;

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
    
    // Initialize secure store encryption key
    if let Err(e) = services::secure_store::initialize_encryption_key() {
        log::warn!("Failed to initialize secure store: {}. Secure storage will not be available.", e);
    } else {
        log::info!("✅ Secure store initialized");
    }
    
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
            
            // Setup popup window position and size saving (with debounce)
            if let Some(popup_window) = app.get_webview_window("popup") {
                use std::sync::Arc;
                use std::sync::Mutex as StdMutex;
                use std::time::Instant;
                
                let app_handle = app.handle().clone();
                
                // Shared state for debouncing
                let last_move_time = Arc::new(StdMutex::new(Instant::now()));
                let last_resize_time = Arc::new(StdMutex::new(Instant::now()));
                let pending_position = Arc::new(StdMutex::new(None::<(i32, i32)>));
                let pending_size = Arc::new(StdMutex::new(None::<(u32, u32)>));
                
                popup_window.on_window_event(move |event| {
                    match event {
                        tauri::WindowEvent::Moved(position) => {
                            let pos_x = position.x;
                            let pos_y = position.y;
                            
                            // Update pending position
                            if let Ok(mut pending) = pending_position.lock() {
                                *pending = Some((pos_x, pos_y));
                            }
                            
                            // Update last move time
                            if let Ok(mut last_time) = last_move_time.lock() {
                                *last_time = Instant::now();
                            }
                            
                            // Schedule save after 500ms
                            let app_clone = app_handle.clone();
                            let last_time_clone = last_move_time.clone();
                            let pending_clone = pending_position.clone();
                            
                            tauri::async_runtime::spawn(async move {
                                tokio::time::sleep(tokio::time::Duration::from_millis(500)).await;
                                
                                // Check if still the last event
                                let should_save = if let Ok(last_time) = last_time_clone.lock() {
                                    last_time.elapsed().as_millis() >= 500
                                } else {
                                    false
                                };
                                
                                if should_save {
                                    if let Ok(mut pending) = pending_clone.lock() {
                                        if let Some((x, y)) = *pending {
                                            if let Ok(store) = app_clone.store("settings.json") {
                                                if let Some(settings_value) = store.get("settings") {
                                                    if let Ok(mut settings) = serde_json::from_value::<crate::services::settings::Settings>(settings_value.clone()) {
                                                        settings.popup_left = x as f64;
                                                        settings.popup_top = y as f64;
                                                        
                                                        if let Ok(value) = serde_json::to_value(&settings) {
                                                            store.set("settings", value);
                                                            let _ = store.save();
                                                            log::debug!("💾 Popup position saved: ({}, {})", x, y);
                                                        }
                                                    }
                                                }
                                            }
                                            *pending = None;
                                        }
                                    }
                                }
                            });
                        },
                        tauri::WindowEvent::Resized(size) => {
                            let width = size.width;
                            let height = size.height;
                            
                            // Update pending size (width + height)
                            if let Ok(mut pending) = pending_size.lock() {
                                *pending = Some((width, height));
                            }
                            
                            // Update last resize time
                            if let Ok(mut last_time) = last_resize_time.lock() {
                                *last_time = Instant::now();
                            }
                            
                            // Schedule save after 500ms
                            let app_clone = app_handle.clone();
                            let last_time_clone = last_resize_time.clone();
                            let pending_clone = pending_size.clone();
                            
                            tauri::async_runtime::spawn(async move {
                                tokio::time::sleep(tokio::time::Duration::from_millis(500)).await;
                                
                                // Check if still the last event
                                let should_save = if let Ok(last_time) = last_time_clone.lock() {
                                    last_time.elapsed().as_millis() >= 500
                                } else {
                                    false
                                };
                                
                                if should_save {
                                    if let Ok(mut pending) = pending_clone.lock() {
                                        if let Some((w, h)) = *pending {
                                            if let Ok(store) = app_clone.store("settings.json") {
                                                if let Some(settings_value) = store.get("settings") {
                                                    if let Ok(mut settings) = serde_json::from_value::<crate::services::settings::Settings>(settings_value.clone()) {
                                                        settings.popup_width = w as f64;
                                                        settings.popup_height = h as f64;
                                                        
                                                        if let Ok(value) = serde_json::to_value(&settings) {
                                                            store.set("settings", value);
                                                            let _ = store.save();
                                                            log::debug!("💾 Popup size saved: {}x{}", w, h);
                                                        }
                                                    }
                                                }
                                            }
                                            *pending = None;
                                        }
                                    }
                                }
                            });
                        },
                        _ => {}
                    }
                });
                
                // Restore popup position from settings (with screen bounds validation)
                let app_handle = app.handle().clone();
                tauri::async_runtime::spawn(async move {
                    if let Ok(store) = app_handle.store("settings.json") {
                        if let Some(settings_value) = store.get("settings") {
                            if let Ok(settings) = serde_json::from_value::<crate::services::settings::Settings>(settings_value.clone()) {
                                if let Some(popup) = app_handle.get_webview_window("popup") {
                                    use tauri::{LogicalPosition, LogicalSize};
                                    
                                    // Apply size from settings first (if valid)
                                    if settings.popup_width > 0.0 && settings.popup_height > 0.0 {
                                        let size = LogicalSize::new(settings.popup_width, settings.popup_height);
                                        let _ = popup.set_size(size);
                                        log::debug!("📏 Popup size set to: {}x{}", settings.popup_width, settings.popup_height);
                                    }
                                    
                                    // Check if should center (first time or explicitly centered)
                                    if !settings.remember_position || settings.popup_left < 0.0 || settings.popup_top < 0.0 {
                                        // Center popup on screen
                                        if let Ok(Some(monitor)) = popup.primary_monitor() {
                                            let monitor_size = monitor.size();
                                            let popup_size = popup.outer_size().unwrap_or(tauri::PhysicalSize::new(500, 400));
                                            let scale_factor = monitor.scale_factor();
                                            
                                            let monitor_width_logical = (monitor_size.width as f64 / scale_factor);
                                            let monitor_height_logical = (monitor_size.height as f64 / scale_factor);
                                            let popup_width_logical = (popup_size.width as f64 / scale_factor);
                                            let popup_height_logical = (popup_size.height as f64 / scale_factor);
                                            
                                            let center_x = (monitor_width_logical - popup_width_logical) / 2.0;
                                            let center_y = (monitor_height_logical - popup_height_logical) / 2.0;
                                            
                                            let position = LogicalPosition::new(center_x, center_y);
                                            let _ = popup.set_position(position);
                                            log::info!("🎯 Popup centered on screen: ({}, {})", center_x, center_y);
                                        }
                                    } else {
                                        // Restore saved position with bounds validation
                                        let mut final_x = settings.popup_left;
                                        let mut final_y = settings.popup_top;
                                        
                                        if let Ok(Some(monitor)) = popup.primary_monitor() {
                                            let monitor_size = monitor.size();
                                            let popup_size = popup.outer_size().unwrap_or(tauri::PhysicalSize::new(500, 400));
                                            
                                            // Convert to physical pixels for comparison
                                            let scale_factor = monitor.scale_factor();
                                            let pos_x_physical = (settings.popup_left * scale_factor) as i32;
                                            let pos_y_physical = (settings.popup_top * scale_factor) as i32;
                                            
                                            let monitor_width = monitor_size.width as i32;
                                            let monitor_height = monitor_size.height as i32;
                                            let popup_width = popup_size.width as i32;
                                            let popup_height = popup_size.height as i32;
                                            
                                            // Check if popup is outside screen bounds
                                            let is_out_of_bounds = 
                                                pos_x_physical < 0 || 
                                                pos_y_physical < 0 || 
                                                pos_x_physical + popup_width > monitor_width ||
                                                pos_y_physical + popup_height > monitor_height;
                                            
                                            if is_out_of_bounds {
                                                // Clamp position to stay within screen
                                                let clamped_x = pos_x_physical.max(0).min(monitor_width - popup_width);
                                                let clamped_y = pos_y_physical.max(0).min(monitor_height - popup_height);
                                                
                                                // Convert back to logical pixels
                                                final_x = (clamped_x as f64 / scale_factor);
                                                final_y = (clamped_y as f64 / scale_factor);
                                                
                                                log::warn!("⚠️  Popup position out of bounds, clamped to: ({}, {})", final_x, final_y);
                                            } else {
                                                log::info!("✅ Popup position valid: ({}, {})", final_x, final_y);
                                            }
                                        }
                                        
                                        let position = LogicalPosition::new(final_x, final_y);
                                        let _ = popup.set_position(position);
                                        log::info!("📍 Popup position restored: ({}, {})", final_x, final_y);
                                    }
                                }
                            }
                        }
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
            // Secure Store
            secure_store::secure_store_set,
            secure_store::secure_store_get,
            secure_store::secure_store_delete,
            secure_store::secure_store_has,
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
