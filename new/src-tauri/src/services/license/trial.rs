use chrono::{DateTime, Utc, Duration};
use serde::{Deserialize, Serialize};
use std::path::PathBuf;
use std::fs;
use super::{HardwareIdService, EncryptionService};

// SINGLE SOURCE OF TRUTH: Trial duration
pub const TRIAL_MINUTES: i64 = 1; // 1 minute trial for testing

#[derive(Debug, Clone, Serialize, Deserialize)]
pub enum TrialStatus {
    Trial,
    Pending,
    Pro,
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct TrialData {
    // Common fields
    pub status: TrialStatus,
    pub hardware_id: String,
    pub created_machine_id: String,
    
    // Trial fields
    pub start_date: DateTime<Utc>,
    pub end_date: DateTime<Utc>,
    pub is_active: bool,
    
    // License fields (for Pending/Pro)
    pub email: Option<String>,
    pub key: Option<String>,
    pub activated_date: Option<DateTime<Utc>>,
    
    // Frontend compatibility fields
    #[serde(skip_serializing_if = "Option::is_none")]
    pub start_time: Option<String>, // ISO 8601 string for frontend
    #[serde(skip_serializing_if = "Option::is_none")]
    pub end_time: Option<String>, // ISO 8601 string for frontend
    #[serde(skip_serializing_if = "Option::is_none")]
    pub state: Option<String>, // "Trial"/"Pending"/"Pro" string for frontend
    #[serde(skip_serializing_if = "Option::is_none")]
    pub remaining_seconds: Option<i64>, // Remaining seconds for frontend
}

impl Default for TrialData {
    fn default() -> Self {
        let now = Utc::now();
        let end = now + Duration::minutes(TRIAL_MINUTES);
        
        Self {
            status: TrialStatus::Trial,
            hardware_id: HardwareIdService::get_hardware_id(),
            created_machine_id: hostname::get()
                .ok()
                .and_then(|s| s.into_string().ok())
                .unwrap_or_else(|| "unknown".to_string()),
            start_date: now,
            end_date: end,
            is_active: true,
            email: None,
            key: None,
            activated_date: None,
            start_time: None,
            end_time: None,
            state: None,
            remaining_seconds: None,
        }
    }
}

pub struct TrialManager {
    encryption: EncryptionService,
    file_path: PathBuf,
}

impl TrialManager {
    pub fn new() -> Result<Self, String> {
        let encryption = EncryptionService::default();
        
        // Get app data directory (Roaming - same as Tauri store)
        let app_data = dirs::config_dir()
            .ok_or("Failed to get app data directory")?;
        
        // Use Tauri bundle identifier for consistency
        let data_dir = app_data.join("com.hokha.autotrans");
        if !data_dir.exists() {
            fs::create_dir_all(&data_dir)
                .map_err(|e| format!("Failed to create data directory: {}", e))?;
        }
        
        let file_path = data_dir.join("license.dat");
        
        Ok(Self {
            encryption,
            file_path,
        })
    }
    
    /// Start trial period
    pub fn start_trial(&self) -> Result<TrialData, String> {
        // Check if trial file already exists
        if self.file_path.exists() {
            return Err("Trial file already exists".to_string());
        }
        
        let trial_data = TrialData::default();
        self.save_trial_data(&trial_data)?;
        
        Ok(trial_data)
    }
    
    /// Load trial data from file
    pub fn load_trial_data(&self) -> Result<TrialData, String> {
        if !self.file_path.exists() {
            return Err("Trial file not found".to_string());
        }
        
        let encrypted = fs::read(&self.file_path)
            .map_err(|e| format!("Failed to read trial file: {}", e))?;
        
        let (is_valid, json) = self.encryption
            .decrypt_and_verify(&encrypted)
            .map_err(|e| format!("Failed to decrypt trial data: {}", e))?;
        
        if !is_valid {
            return Err("Trial file tampered or invalid signature".to_string());
        }
        
        let data: TrialData = serde_json::from_str(&json)
            .map_err(|e| format!("Failed to parse trial data: {}", e))?;
        
        Ok(data)
    }
    
    /// Save trial data to file
    fn save_trial_data(&self, data: &TrialData) -> Result<(), String> {
        let json = serde_json::to_string_pretty(data)
            .map_err(|e| format!("Failed to serialize trial data: {}", e))?;
        
        let encrypted = self.encryption
            .encrypt_with_signature(&json)
            .map_err(|e| format!("Failed to encrypt trial data: {}", e))?;
        
        fs::write(&self.file_path, encrypted)
            .map_err(|e| format!("Failed to write trial file: {}", e))?;
        
        Ok(())
    }
    
    /// Check if trial is still active
    pub fn is_trial_active(&self) -> Result<bool, String> {
        let data = self.load_trial_data()?;
        
        match data.status {
            TrialStatus::Trial => {
                let now = Utc::now();
                Ok(data.is_active && now < data.end_date)
            }
            _ => Ok(false),
        }
    }
    
    /// Check if trial is expired
    pub fn is_trial_expired(&self) -> Result<bool, String> {
        let data = self.load_trial_data()?;
        
        match data.status {
            TrialStatus::Trial => {
                let now = Utc::now();
                Ok(now >= data.end_date)
            }
            TrialStatus::Pending | TrialStatus::Pro => Ok(false),
        }
    }
    
    /// Get remaining time
    pub fn get_remaining_time(&self) -> Result<Duration, String> {
        let data = self.load_trial_data()?;
        let now = Utc::now();
        
        if now >= data.end_date {
            Ok(Duration::zero())
        } else {
            Ok(data.end_date - now)
        }
    }
    
    /// Get trial info (with frontend-compatible fields)
    pub fn get_trial_info(&self) -> Result<TrialData, String> {
        let mut data = self.load_trial_data()?;
        
        // Populate frontend-compatible fields
        data.start_time = Some(data.start_date.to_rfc3339());
        data.end_time = Some(data.end_date.to_rfc3339());
        data.state = Some(match data.status {
            TrialStatus::Trial => "Trial".to_string(),
            TrialStatus::Pending => "Pending".to_string(),
            TrialStatus::Pro => "Pro".to_string(),
        });
        
        // Calculate remaining seconds
        let now = Utc::now();
        let remaining = if now >= data.end_date {
            0
        } else {
            (data.end_date - now).num_seconds()
        };
        data.remaining_seconds = Some(remaining);
        
        Ok(data)
    }
    
    /// Check if trial file exists
    pub fn has_trial_file(&self) -> bool {
        self.file_path.exists()
    }
    
    /// Update status to Pending (after registration)
    pub fn update_to_pending(&self, email: String) -> Result<(), String> {
        let mut data = self.load_trial_data()?;
        
        data.status = TrialStatus::Pending;
        data.email = Some(email);
        data.is_active = false;
        
        self.save_trial_data(&data)
    }
    
    /// Update status to Pro (after activation)
    pub fn update_to_pro(&self, email: String, key: String) -> Result<(), String> {
        let mut data = self.load_trial_data()?;
        
        data.status = TrialStatus::Pro;
        data.email = Some(email);
        data.key = Some(key);
        data.activated_date = Some(Utc::now());
        data.is_active = false;
        
        self.save_trial_data(&data)
    }
    
    /// Recreate trial from sheet data (recovery)
    pub fn recreate_trial_from_sheet(&self, start: DateTime<Utc>, end: DateTime<Utc>) -> Result<(), String> {
        // Delete old file if exists
        if self.file_path.exists() {
            fs::remove_file(&self.file_path)
                .map_err(|e| format!("Failed to delete old trial file: {}", e))?;
        }
        
        let trial_data = TrialData {
            status: TrialStatus::Trial,
            hardware_id: HardwareIdService::get_hardware_id(),
            created_machine_id: hostname::get()
                .ok()
                .and_then(|s| s.into_string().ok())
                .unwrap_or_else(|| "unknown".to_string()),
            start_date: start,
            end_date: end,
            is_active: true,
            email: None,
            key: None,
            activated_date: None,
            start_time: None,
            end_time: None,
            state: None,
            remaining_seconds: None,
        };
        
        self.save_trial_data(&trial_data)
    }
    
    /// Recreate Pro from sheet data (recovery)
    pub fn recreate_pro_from_sheet(&self, email: String, key: String, activated: DateTime<Utc>) -> Result<(), String> {
        // Delete old file if exists
        if self.file_path.exists() {
            fs::remove_file(&self.file_path)
                .map_err(|e| format!("Failed to delete old file: {}", e))?;
        }
        
        let trial_data = TrialData {
            status: TrialStatus::Pro,
            hardware_id: HardwareIdService::get_hardware_id(),
            created_machine_id: hostname::get()
                .ok()
                .and_then(|s| s.into_string().ok())
                .unwrap_or_else(|| "unknown".to_string()),
            start_date: Utc::now(),
            end_date: Utc::now(),
            is_active: false,
            email: Some(email),
            key: Some(key),
            activated_date: Some(activated),
            start_time: None,
            end_time: None,
            state: None,
            remaining_seconds: None,
        };
        
        self.save_trial_data(&trial_data)
    }
    
    /// Get license file path
    pub fn get_license_file_path(&self) -> &PathBuf {
        &self.file_path
    }
}

impl Default for TrialManager {
    fn default() -> Self {
        Self::new().expect("Failed to create TrialManager")
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::fs;
    
    #[test]
    fn test_start_trial() {
        let manager = TrialManager::new().unwrap();
        
        // Clean up if exists
        if manager.file_path.exists() {
            fs::remove_file(&manager.file_path).ok();
        }
        
        let trial = manager.start_trial().unwrap();
        
        assert!(matches!(trial.status, TrialStatus::Trial));
        assert!(trial.is_active);
        assert!(trial.end_date > trial.start_date);
        
        // Clean up
        fs::remove_file(&manager.file_path).ok();
    }
    
    #[test]
    fn test_load_save_trial() {
        let manager = TrialManager::new().unwrap();
        
        // Clean up if exists
        if manager.file_path.exists() {
            fs::remove_file(&manager.file_path).ok();
        }
        
        let trial = manager.start_trial().unwrap();
        let loaded = manager.load_trial_data().unwrap();
        
        assert_eq!(trial.hardware_id, loaded.hardware_id);
        assert!(matches!(loaded.status, TrialStatus::Trial));
        
        // Clean up
        fs::remove_file(&manager.file_path).ok();
    }
    
    #[test]
    fn test_update_to_pending() {
        let manager = TrialManager::new().unwrap();
        
        // Clean up if exists
        if manager.file_path.exists() {
            fs::remove_file(&manager.file_path).ok();
        }
        
        manager.start_trial().unwrap();
        manager.update_to_pending("test@example.com".to_string()).unwrap();
        
        let data = manager.load_trial_data().unwrap();
        assert!(matches!(data.status, TrialStatus::Pending));
        assert_eq!(data.email, Some("test@example.com".to_string()));
        
        // Clean up
        fs::remove_file(&manager.file_path).ok();
    }
}
