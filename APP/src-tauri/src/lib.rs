mod commands;
mod services;
mod error;

use commands::{settings, license, translation, hotkey, clipboard, secure_store, voice_to_text};
use services::hotkey::{HotkeyManager, setup_hotkey_handler};
use services::clipboard::ClipboardService;
use services::window_manager::WindowManager;
use tauri::{Manager, menu::{Menu, MenuItem}, tray::{TrayIconBuilder, TrayIconEvent}};
use tauri_plugin_store::StoreExt;
use std::sync::Mutex;

// Win32 hotkey manager (Windows-only) - NEW: Using win-hotkeys crate
#[cfg(target_os = "windows")]
use services::hotkey_winhotkeys::HotkeyService;
#[cfg(target_os = "windows")]
use services::vk_capture::VKCaptureService;

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    // Initialize logger with file output
    use std::fs;
    use std::io::Write;

    // Get log directory: %LOCALAPPDATA%\AutoTrans\logs\
    let log_dir = dirs::data_local_dir()
        .expect("Failed to get local data directory")
        .join("AutoTrans")
        .join("logs");

    // Create log directory if not exists
    if let Err(e) = fs::create_dir_all(&log_dir) {
        eprintln!("Failed to create log directory: {}", e);
    }

    let log_file_path = log_dir.join("app.log");
    let log_file_path_clone = log_file_path.clone(); // Clone for use in closure

    // Open log file in append mode
    let log_file = match fs::OpenOptions::new()
        .create(true)
        .append(true)
        .open(&log_file_path)
    {
        Ok(file) => file,
        Err(e) => {
            eprintln!("Failed to open log file: {}", e);
            eprintln!("Falling back to stdout only");
            // Fallback to stdout only
            env_logger::Builder::from_default_env()
                .filter_level(log::LevelFilter::Info)
                .init();
            log::info!("=== AutoTrans Starting (stdout only) ===");
            log::info!("Version: 0.1.0");
            log::info!("Built with Tauri + Rust");
            log::warn!("Failed to initialize file logging: {}", e);

            // Continue with rest of initialization
            initialize_app();
            return;
        }
    };

    // Configure logger to write to both file and stdout
    env_logger::Builder::from_default_env()
        .filter_level(log::LevelFilter::Info)
        .format(move |buf, record| {
            use std::io::Write as _;

            let timestamp = chrono::Local::now().format("%Y-%m-%d %H:%M:%S%.3f");
            let level = record.level();
            let target = record.target();
            let message = record.args();

            let formatted = format!("[{}] {} [{}] {}\n", timestamp, level, target, message);

            // Write to stdout
            print!("{}", formatted);

            // Write to file (clone file handle for each write)
            if let Ok(mut file) = fs::OpenOptions::new()
                .create(true)
                .append(true)
                .open(&log_file_path_clone)
            {
                let _ = file.write_all(formatted.as_bytes());
            }

            Ok(())
        })
        .init();

    log::info!("=== AutoTrans Starting ===");
    log::info!("Version: 0.1.0");
    log::info!("Built with Tauri + Rust");
    log::info!("Log file: {}", log_file_path.display());

    initialize_app();
}

fn initialize_app() {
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
        .plugin(tauri_plugin_oauth::init())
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

            // Initialize Voice-to-Text Pipeline
            let voice_pipeline = services::voice_to_text::VoicePipeline::new(app.handle().clone());
            app.manage(Mutex::new(voice_pipeline));
            log::info!("✅ Voice-to-Text pipeline initialized");
            
            // Load voice config from settings (async)
            let app_handle = app.handle().clone();
            tauri::async_runtime::spawn(async move {
                if let Ok(settings) = commands::settings::get_settings(app_handle.clone()).await {
                    if let Some(voice_config) = settings.voice {
                        if let Some(pipeline) = app_handle.try_state::<Mutex<services::voice_to_text::VoicePipeline>>() {
                            if let Ok(p) = pipeline.lock() {
                                p.update_config(voice_config.clone());
                                log::info!("✅ Voice config loaded from settings (has_api_key: {})", 
                                    !voice_config.soniox_api_key.is_empty());
                            }
                        }
                    }
                }
            });
            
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
            
            // Setup popup window: Restore position/size, then register event listeners
            let app_handle_for_popup = app.handle().clone();
            tauri::async_runtime::spawn(async move {
                use std::sync::Arc;
                use std::sync::Mutex as StdMutex;
                use std::time::Instant;
                use tauri::{LogicalPosition, LogicalSize};
                
                // Load settings or use defaults
                let settings = if let Ok(store) = app_handle_for_popup.store("settings.json") {
                    if let Some(settings_value) = store.get("settings") {
                        serde_json::from_value::<crate::services::settings::Settings>(settings_value.clone()).ok()
                    } else {
                        None
                    }
                } else {
                    None
                }.unwrap_or_else(|| {
                    log::info!("First run - using defaults");
                    crate::services::settings::Settings::default()
                });
                
                // Restore popup position and size
                if let Some(popup) = app_handle_for_popup.get_webview_window("popup") {
                    
                    // Apply size
                    if settings.popup_width > 0.0 && settings.popup_height > 0.0 {
                        let size = LogicalSize::new(settings.popup_width, settings.popup_height);
                        let _ = popup.set_size(size);
                        log::info!("Restore size: {:.0}x{:.0}", settings.popup_width, settings.popup_height);
                    }
                    
                    // Apply position
                    if !settings.remember_position || settings.popup_left < 0.0 || settings.popup_top < 0.0 {
                        // Center on first run
                        if let Ok(Some(monitor)) = popup.primary_monitor() {
                            let monitor_size = monitor.size();
                            let popup_size = popup.outer_size().unwrap_or(tauri::PhysicalSize::new(300, 100));
                            let scale = monitor.scale_factor();
                            
                            let center_x = ((monitor_size.width as f64 / scale) - (popup_size.width as f64 / scale)) / 2.0;
                            let center_y = ((monitor_size.height as f64 / scale) - (popup_size.height as f64 / scale)) / 2.0;
                            
                            let _ = popup.set_position(LogicalPosition::new(center_x, center_y));
                            log::info!("Popup centered: ({:.0}, {:.0})", center_x, center_y);
                        }
                    } else {
                        // Restore saved position (no bounds check - user controls)
                        let _ = popup.set_position(LogicalPosition::new(settings.popup_left, settings.popup_top));
                        log::info!("Restore position: ({:.0}, {:.0})", settings.popup_left, settings.popup_top);
                    }
                }
                
                // Wait for restore to complete
                tokio::time::sleep(tokio::time::Duration::from_millis(100)).await;
                
                // Register event listeners for auto-save
                if let Some(popup_window) = app_handle_for_popup.get_webview_window("popup") {
                    let app_handle = app_handle_for_popup.clone();
                    
                    // Debouncing state
                    let last_move_time = Arc::new(StdMutex::new(Instant::now()));
                    let last_resize_time = Arc::new(StdMutex::new(Instant::now()));
                    let pending_position = Arc::new(StdMutex::new(None::<(i32, i32)>));
                    let pending_size = Arc::new(StdMutex::new(None::<(u32, u32)>));
                    
                    // Protection: Ignore spurious events for 3s after restore
                    let restore_completed_at = Arc::new(StdMutex::new(Instant::now()));
                    
                    let popup_for_visible_check = popup_window.clone();
                    
                    popup_window.on_window_event(move |event| {
                    match event {
                        tauri::WindowEvent::Moved(position) => {
                            // Only save if visible
                            if let Ok(is_visible) = popup_for_visible_check.is_visible() {
                                if !is_visible { return; }
                            }
                            
                            // Ignore within 3s after restore
                            if let Ok(restore_time) = restore_completed_at.lock() {
                                if restore_time.elapsed().as_secs() < 3 { return; }
                            }
                            
                            // Convert Physical → Logical (prevent drift)
                            let (x, y) = if let Ok(Some(monitor)) = popup_for_visible_check.primary_monitor() {
                                let scale = monitor.scale_factor();
                                (position.x as f64 / scale, position.y as f64 / scale)
                            } else {
                                (position.x as f64, position.y as f64)
                            };
                            
                            // Queue for save
                            if let Ok(mut pending) = pending_position.lock() {
                                *pending = Some((x as i32, y as i32));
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
                            // Only save if visible
                            if let Ok(is_visible) = popup_for_visible_check.is_visible() {
                                if !is_visible { return; }
                            }
                            
                            // Ignore within 3s after restore
                            if let Ok(restore_time) = restore_completed_at.lock() {
                                if restore_time.elapsed().as_secs() < 3 { return; }
                            }
                            
                            // Convert Physical → Logical (prevent inflation)
                            let (w, h) = if let Ok(Some(monitor)) = popup_for_visible_check.primary_monitor() {
                                let scale = monitor.scale_factor();
                                (size.width as f64 / scale, size.height as f64 / scale)
                            } else {
                                (size.width as f64, size.height as f64)
                            };
                            
                            // Queue for save
                            if let Ok(mut pending) = pending_size.lock() {
                                *pending = Some((w as u32, h as u32));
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
                    
                    log::info!("✅ Popup event listeners registered (after restore)");
                }
            });
            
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
            // Google Sign-In + License Activation
            license::google_is_signed_in,
            license::google_signin,
            license::google_complete_signin,
            license::google_signout,
            license::google_get_email,
            license::register_for_pro,
            license::activate_license_key,
            license::sync_trial_with_sheet,
            // Translation
            translation::translate_text,
            translation::detect_language,
            translation::translate_smart,
            // Hotkey (plugin-based)
            hotkey::register_hotkey,
            hotkey::unregister_hotkey,
            hotkey::get_current_hotkey,
            hotkey::is_hotkey_registered,
            // Binding commands
            hotkey::get_bindings,
            hotkey::get_default_bindings,
            hotkey::change_binding,
            hotkey::reset_binding,
            hotkey::suspend_binding,
            hotkey::resume_binding,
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
            // Voice-to-Text
            voice_to_text::start_voice_recording,
            voice_to_text::stop_voice_recording,
            voice_to_text::get_mic_devices,
            voice_to_text::get_voice_config,
            voice_to_text::save_voice_config,
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
