use crate::services::license::{
    TrialManager, TrialData, TrialStatus, HardwareIdService, HardwareInfo
};
use crate::services::simple_cache::{self, SetItemOptions};
use crate::services::logger::{log_with_context, log_failed, PerfTracker};
use tauri::{AppHandle, Manager};

#[tauri::command]
pub async fn start_trial(app: AppHandle) -> Result<TrialData, String> {
    let tracker = PerfTracker::new("start_trial");
    
    let manager = TrialManager::new().map_err(|e| {
        log_failed("start_trial", &e);
        e
    })?;
    
    let trial_data = manager.start_trial().map_err(|e| {
        log_failed("start_trial", &e);
        e
    })?;
    
    // Clear cache after starting trial
    let _ = simple_cache::remove(&app, "license_state");
    
    let email = trial_data.email.as_deref().unwrap_or("");
    log_with_context(log::Level::Info, "Trial started", &[
        ("email", email),
    ]);
    tracker.complete();
    Ok(trial_data)
}

#[tauri::command]
pub async fn get_trial_info() -> Result<TrialData, String> {
    let manager = TrialManager::new()?;
    manager.get_trial_info()
}

#[tauri::command]
pub async fn check_trial_active() -> Result<bool, String> {
    let manager = TrialManager::new()?;
    manager.is_trial_active()
}

#[tauri::command]
pub async fn check_trial_expired() -> Result<bool, String> {
    let manager = TrialManager::new()?;
    manager.is_trial_expired()
}

#[tauri::command]
pub async fn get_remaining_minutes() -> Result<i64, String> {
    let manager = TrialManager::new()?;
    let duration = manager.get_remaining_time()?;
    Ok(duration.num_minutes())
}

#[tauri::command]
pub async fn update_to_pending(app: AppHandle, email: String) -> Result<(), String> {
    let tracker = PerfTracker::new("update_to_pending")
        .with_context("email", &email);
    
    let manager = TrialManager::new().map_err(|e| {
        log_failed("update_to_pending", &e);
        e
    })?;
    
    manager.update_to_pending(email).map_err(|e| {
        log_failed("update_to_pending", &e);
        e
    })?;
    
    // Clear license cache when status changes
    let _ = simple_cache::remove(&app, "license_state");
    
    log_with_context(log::Level::Info, "License updated to Pending", &[]);
    tracker.complete();
    Ok(())
}

#[tauri::command]
pub async fn update_to_pro(app: AppHandle, email: String, key: String) -> Result<(), String> {
    let tracker = PerfTracker::new("update_to_pro")
        .with_context("email", &email);
    
    let manager = TrialManager::new().map_err(|e| {
        log_failed("update_to_pro", &e);
        e
    })?;
    
    manager.update_to_pro(email, key).map_err(|e| {
        log_failed("update_to_pro", &e);
        e
    })?;
    
    // Clear license cache when status changes to Pro
    let _ = simple_cache::remove(&app, "license_state");
    
    log_with_context(log::Level::Info, "License upgraded to Pro", &[]);
    tracker.complete();
    Ok(())
}

#[tauri::command]
pub async fn get_hardware_info() -> Result<HardwareInfo, String> {
    Ok(HardwareIdService::get_hardware_info())
}

#[tauri::command]
pub async fn get_hardware_id() -> Result<String, String> {
    Ok(HardwareIdService::get_hardware_id())
}

#[tauri::command]
pub async fn has_trial_file() -> Result<bool, String> {
    let manager = TrialManager::new()?;
    Ok(manager.has_trial_file())
}

#[tauri::command]
pub async fn get_license_state(app: AppHandle) -> Result<TrialStatus, String> {
    let tracker = PerfTracker::new("get_license_state");
    
    // Try to get from cache first (5 minutes TTL)
    let cache_key = "license_state";
    if let Ok(Some(cached_value)) = simple_cache::get(&app, cache_key) {
        if let Ok(status) = serde_json::from_value::<TrialStatus>(cached_value) {
            log_with_context(log::Level::Debug, "License state from cache", &[
                ("status", match status {
                    TrialStatus::Trial => "Trial",
                    TrialStatus::Pending => "Pending",
                    TrialStatus::Pro => "Pro",
                }),
            ]);
            tracker.complete();
            return Ok(status);
        }
    }
    
    // Cache miss or expired, get fresh data
    let manager = TrialManager::new().map_err(|e| {
        log_failed("get_license_state", &e);
        e
    })?;
    
    let trial_data = manager.get_trial_info().map_err(|e| {
        log_failed("get_license_state", &e);
        e
    })?;
    
    // Cache the result for 5 minutes (300 seconds)
    let status_value = serde_json::to_value(&trial_data.status).unwrap();
    let _ = simple_cache::set(
        &app,
        cache_key,
        status_value,
        Some(SetItemOptions { ttl: Some(300) })
    );
    
    let email = trial_data.email.as_deref().unwrap_or("");
    log_with_context(log::Level::Info, "License state fetched and cached", &[
        ("status", match trial_data.status {
            TrialStatus::Trial => "Trial",
            TrialStatus::Pending => "Pending",
            TrialStatus::Pro => "Pro",
        }),
        ("email", email),
    ]);
    
    tracker.complete();
    Ok(trial_data.status)
}
