/// Tauri commands for secure storage operations
/// 
/// Provides frontend access to encrypted key-value storage for sensitive data.

use crate::services::secure_store::{secure_delete, secure_get, secure_has, secure_set};
use crate::services::logger::{log_with_context, log_failed, PerfTracker};
use tauri::AppHandle;

#[tauri::command]
pub async fn secure_store_set(app: AppHandle, key: String, value: String) -> Result<(), String> {
    let tracker = PerfTracker::new("secure_store_set")
        .with_context("key", &key);
    
    secure_set(&app, &key, &value)?;
    
    log_with_context(log::Level::Info, "Secure data stored", &[
        ("key", &key),
    ]);
    tracker.complete();
    Ok(())
}

#[tauri::command]
pub async fn secure_store_get(app: AppHandle, key: String) -> Result<Option<String>, String> {
    let tracker = PerfTracker::new("secure_store_get")
        .with_context("key", &key);
    
    let value = secure_get(&app, &key)?;
    
    let has_value = value.is_some().to_string();
    log_with_context(log::Level::Debug, "Secure data retrieved", &[
        ("key", &key),
        ("has_value", &has_value),
    ]);
    tracker.complete();
    Ok(value)
}

#[tauri::command]
pub async fn secure_store_delete(app: AppHandle, key: String) -> Result<(), String> {
    let tracker = PerfTracker::new("secure_store_delete")
        .with_context("key", &key);
    
    secure_delete(&app, &key)?;
    
    log_with_context(log::Level::Info, "Secure data deleted", &[
        ("key", &key),
    ]);
    tracker.complete();
    Ok(())
}

#[tauri::command]
pub async fn secure_store_has(app: AppHandle, key: String) -> Result<bool, String> {
    let tracker = PerfTracker::new("secure_store_has")
        .with_context("key", &key);
    
    let exists = secure_has(&app, &key)?;
    
    log_with_context(log::Level::Debug, "Secure data existence checked", &[
        ("key", &key),
        ("exists", &exists.to_string()),
    ]);
    tracker.complete();
    Ok(exists)
}
