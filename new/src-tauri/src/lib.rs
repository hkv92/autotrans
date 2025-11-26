mod commands;
mod services;

use commands::{settings, license, translation, hotkey, clipboard};
use services::hotkey::{HotkeyManager, setup_hotkey_handler};
use services::clipboard::ClipboardService;

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    // Initialize logger
    env_logger::Builder::from_default_env()
        .filter_level(log::LevelFilter::Info)
        .init();
    
    log::info!("=== AutoTrans Starting ===");
    log::info!("Version: 0.1.0");
    log::info!("Built with Tauri + Rust");
    
    tauri::Builder::default()
        .plugin(tauri_plugin_opener::init())
        .plugin(tauri_plugin_store::Builder::new().build())
        .plugin(tauri_plugin_shell::init())
        .plugin(tauri_plugin_global_shortcut::Builder::new().build())
        .setup(|app| {
            // Setup hotkey event handler
            setup_hotkey_handler(&app.handle());
            Ok(())
        })
        .manage(HotkeyManager::new())
        .manage(ClipboardService::new().expect("Failed to initialize clipboard"))
        .invoke_handler(tauri::generate_handler![
            settings::get_settings,
            settings::save_settings,
            settings::reset_settings,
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
            translation::translate_text,
            translation::detect_language,
            translation::translate_smart,
            hotkey::register_hotkey,
            hotkey::unregister_hotkey,
            hotkey::get_current_hotkey,
            hotkey::is_hotkey_registered,
            clipboard::get_clipboard_text,
            clipboard::set_clipboard_text,
            clipboard::clear_clipboard,
            clipboard::simulate_paste,
            clipboard::simulate_copy,
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
