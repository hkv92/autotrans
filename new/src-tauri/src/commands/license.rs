use crate::services::license::{
    TrialManager, TrialData, TrialStatus, HardwareIdService, HardwareInfo
};

#[tauri::command]
pub async fn start_trial() -> Result<TrialData, String> {
    let manager = TrialManager::new()?;
    manager.start_trial()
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
pub async fn update_to_pending(email: String) -> Result<(), String> {
    let manager = TrialManager::new()?;
    manager.update_to_pending(email)
}

#[tauri::command]
pub async fn update_to_pro(email: String, key: String) -> Result<(), String> {
    let manager = TrialManager::new()?;
    manager.update_to_pro(email, key)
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
pub async fn get_license_state() -> Result<TrialStatus, String> {
    let manager = TrialManager::new()?;
    let trial_data = manager.get_trial_info()?;
    Ok(trial_data.status)
}
