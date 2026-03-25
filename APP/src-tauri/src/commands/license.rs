use crate::services::license::{
    TrialManager, TrialData, TrialStatus, HardwareIdService, HardwareInfo,
    GoogleSheetsService, SheetSyncResult, OAuthManager, UserInfo, LicenseKeyService
};
use crate::services::simple_cache::{self, SetItemOptions};
use crate::services::logger::{log_with_context, log_failed, PerfTracker};
use tauri::AppHandle;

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
    let status_value = serde_json::to_value(&trial_data.status)
        .unwrap_or(serde_json::Value::Null);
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

// ═══════════════════════════════════════════════════════════════
// Google Sign-In + License Activation Flow
// ═══════════════════════════════════════════════════════════════

/// Check if user is signed in with Google
#[tauri::command]
pub async fn google_is_signed_in() -> Result<bool, String> {
    let oauth = OAuthManager::new()?;
    Ok(oauth.is_authorized())
}

/// Sign in with Google using tauri-plugin-oauth
/// Returns OAuth state and redirect URI (frontend will handle the callback)
#[tauri::command]
pub async fn google_signin() -> Result<GoogleSignInResult, String> {
    let tracker = PerfTracker::new("google_signin");
    
    let oauth = OAuthManager::new().map_err(|e| {
        log_failed("google_signin", &e);
        e
    })?;
    
    // Check if already authorized
    if oauth.is_authorized() {
        log_with_context(log::Level::Info, "Already signed in, returning cached user info", &[]);
        let user_info = oauth.get_user_info().await.map_err(|e| {
            log_failed("google_signin", &e);
            e
        })?;
        
        tracker.complete();
        return Ok(GoogleSignInResult {
            user_info: Some(user_info),
            auth_url: None,
            state: None,
        });
    }
    
    // Generate random state for CSRF protection
    let state = format!("state_{}", rand::random::<u64>());
    
    log_with_context(log::Level::Info, "Google Sign-In: returning auth URL for frontend", &[
        ("state", &state),
    ]);
    
    tracker.complete();
    Ok(GoogleSignInResult {
        user_info: None,
        auth_url: Some(oauth.get_client_id().to_string()), // Will be built by frontend with port
        state: Some(state),
    })
}

#[derive(serde::Serialize)]
pub struct GoogleSignInResult {
    user_info: Option<UserInfo>,
    auth_url: Option<String>,  // Client ID for frontend to build URL
    state: Option<String>,
}

/// Complete Google OAuth flow after receiving callback
#[tauri::command]
pub async fn google_complete_signin(code: String, redirect_uri: String) -> Result<UserInfo, String> {
    let tracker = PerfTracker::new("google_complete_signin");
    
    log_with_context(log::Level::Info, "Completing Google Sign-In with authorization code", &[]);
    
    let oauth = OAuthManager::new().map_err(|e| {
        log_failed("google_complete_signin", &e);
        e
    })?;
    
    // Exchange code for tokens and get user info
    let user_info = oauth.exchange_code(&code, &redirect_uri).await.map_err(|e| {
        log_failed("google_complete_signin", &e);
        e
    })?;
    
    log_with_context(log::Level::Info, "Google Sign-In completed successfully", &[
        ("email", &user_info.email),
    ]);
    
    tracker.complete();
    Ok(user_info)
}

/// Sign out from Google
#[tauri::command]
pub async fn google_signout() -> Result<(), String> {
    let tracker = PerfTracker::new("google_signout");
    
    let oauth = OAuthManager::new().map_err(|e| {
        log_failed("google_signout", &e);
        e
    })?;
    
    oauth.logout().await.map_err(|e| {
        log_failed("google_signout", &e);
        e
    })?;
    
    log_with_context(log::Level::Info, "Google Sign-Out successful", &[]);
    tracker.complete();
    Ok(())
}

/// Get current signed-in user email
#[tauri::command]
pub async fn google_get_email() -> Result<String, String> {
    let oauth = OAuthManager::new()?;
    oauth.get_user_email().await
}

/// Register for PRO license
/// Steps:
/// 1. Check if hardware_id exists in Sheet
/// 2. Generate license key
/// 3. Write/Update activation request in Sheet
/// 4. Return key for display to user
#[tauri::command]
pub async fn register_for_pro(email: String) -> Result<String, String> {
    let tracker = PerfTracker::new("register_for_pro")
        .with_context("email", &email);
    
    log::info!("╔═══════════════════════════════════════════════════════════════╗");
    log::info!("║              🎯 REGISTERING FOR PRO LICENSE                  ║");
    log::info!("╚═══════════════════════════════════════════════════════════════╝");
    log::info!("📧 Email: {}", email);
    
    let sheets_service = GoogleSheetsService::new().map_err(|e| {
        log_failed("register_for_pro", &e);
        e
    })?;
    
    let hardware_id = HardwareIdService::get_hardware_id();
    log::info!("🔑 Hardware ID: {}", hardware_id);
    
    // Check if hardware_id exists in Sheet
    log::info!("🔍 Step 1/4: Checking if machine exists in Sheet...");
    let existing = sheets_service.check_status_by_hardware(&hardware_id).await?;
    
    let should_overwrite = if let Some(data) = existing {
        log::info!("📋 Machine found in Sheet - Status: {}", data.status);
        
        // Check status
        if data.status.to_uppercase() == "PRO" {
            // Already Pro → Check email
            let existing_email = data.email.as_deref().unwrap_or("");
            if existing_email.to_lowercase() == email.to_lowercase() {
                log::info!("✅ Machine already Pro with same email - Re-activation mode");
                false // Don't overwrite, just return existing key
            } else {
                log::error!("❌ Machine already Pro with different email");
                return Err(format!("Máy này đã kích hoạt với email khác. Liên hệ: 0376838024"));
            }
        } else {
            // Status = Trial/Pending → Will overwrite
            log::info!("🔄 Status is Trial/Pending - Will update this row");
            true
        }
    } else {
        log::error!("❌ Machine not found in Sheet");
        return Err("Máy này chưa đăng ký. Liên hệ: 0376838024".to_string());
    };
    
    // Generate license key
    log::info!("🔑 Step 2/4: Generating license key...");
    let key = LicenseKeyService::generate_key(&email, &hardware_id);
    log::info!("✅ Key generated: {}", key);
    
    // Write to Sheet
    log::info!("📝 Step 3/4: Writing to Sheet - Overwrite: {}", should_overwrite);
    if should_overwrite {
        sheets_service.update_pending_activation_request(&hardware_id, &email, &key).await.map_err(|e| {
            log_failed("register_for_pro", &e);
            e
        })?;
        log::info!("✅ Updated existing row in Sheet");
    } else {
        // Already Pro - No need to write
        log::info!("✅ Already Pro - No Sheet update needed");
    }
    
    log::info!("✅ Step 4/4: Registration completed successfully!");
    log::info!("╔═══════════════════════════════════════════════════════════════╗");
    log::info!("║           📧 KEY GENERATED - SHOW TO USER                    ║");
    log::info!("╚═══════════════════════════════════════════════════════════════╝");
    
    log_with_context(log::Level::Info, "Pro registration completed", &[
        ("email", &email),
        ("key_prefix", &key[..8]),
    ]);
    tracker.complete();
    
    Ok(key)
}

/// Activate license key
/// Steps:
/// 1. Validate key format
/// 2. Verify key matches email + hardware_id
/// 3. Update local file to Pro
/// 4. Update Sheet status to Pro
#[tauri::command]
pub async fn activate_license_key(app: AppHandle, email: String, key: String) -> Result<(), String> {
    let tracker = PerfTracker::new("activate_license_key")
        .with_context("email", &email);
    
    log::info!("╔═══════════════════════════════════════════════════════════════╗");
    log::info!("║              🚀 ACTIVATING LICENSE KEY                       ║");
    log::info!("╚═══════════════════════════════════════════════════════════════╝");
    log::info!("📧 Email: {}", email);
    log::info!("🔑 Key: {}", key);
    
    // Step 1: Validate key format
    log::info!("🔍 Step 1/4: Validating key format...");
    if !LicenseKeyService::is_valid_key_format(&key) {
        log::error!("❌ Invalid key format");
        return Err("Key không đúng định dạng. Format: KEY-XXXX-XXXX-XXXX-XXXX".to_string());
    }
    log::info!("✅ Key format valid");
    
    // Step 2: Verify key
    let hardware_id = HardwareIdService::get_hardware_id();
    log::info!("🔍 Step 2/4: Verifying key...");
    log::info!("   Hardware ID: {}", hardware_id);
    
    if !LicenseKeyService::verify_key(&email, &key, &hardware_id) {
        log::error!("❌ Key verification failed");
        return Err("Key không hợp lệ. Vui lòng kiểm tra lại email và key.".to_string());
    }
    log::info!("✅ Key verified successfully");
    
    // Step 3: Update local file to Pro
    log::info!("💾 Step 3/4: Updating local file to Pro...");
    let trial_manager = TrialManager::new().map_err(|e| {
        log_failed("activate_license_key", &e);
        e
    })?;
    
    trial_manager.update_to_pro(email.clone(), key.clone()).map_err(|e| {
        log_failed("activate_license_key", &e);
        e
    })?;
    log::info!("✅ Local file updated to Pro");
    
    // Step 4: Update Sheet status to Pro
    log::info!("📝 Step 4/4: Updating Sheet status to Pro...");
    let sheets_service = GoogleSheetsService::new().map_err(|e| {
        log_failed("activate_license_key", &e);
        e
    })?;
    
    sheets_service.update_pro_status(&email, &hardware_id).await.map_err(|e| {
        log_failed("activate_license_key", &e);
        e
    })?;
    log::info!("✅ Sheet status updated to Pro");
    
    // Clear license cache
    let _ = simple_cache::remove(&app, "license_state");
    
    log::info!("╔═══════════════════════════════════════════════════════════════╗");
    log::info!("║           🎉 LICENSE ACTIVATED SUCCESSFULLY!                 ║");
    log::info!("╚═══════════════════════════════════════════════════════════════╝");
    
    log_with_context(log::Level::Info, "License activated successfully", &[
        ("email", &email),
    ]);
    tracker.complete();
    
    Ok(())
}

/// Sync trial data with Sheet (for recovery/startup)
#[tauri::command]
pub async fn sync_trial_with_sheet() -> Result<SheetSyncResult, String> {
    let tracker = PerfTracker::new("sync_trial_with_sheet");
    
    let service = GoogleSheetsService::new().map_err(|e| {
        log_failed("sync_trial_with_sheet", &e);
        e
    })?;
    
    let hardware_id = HardwareIdService::get_hardware_id();
    let result = service.sync_with_sheet(&hardware_id).await.map_err(|e| {
        log_failed("sync_trial_with_sheet", &e);
        e
    })?;
    
    log_with_context(log::Level::Info, "Sheet sync completed", &[
        ("is_new_machine", if result.is_new_machine { "true" } else { "false" }),
    ]);
    tracker.complete();
    Ok(result)
}
