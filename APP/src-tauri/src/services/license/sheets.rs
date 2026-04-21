use google_sheets4::{
    api::ValueRange,
    Sheets,
};
use hyper_rustls::HttpsConnectorBuilder;
use hyper_util::{client::legacy::Client, rt::TokioExecutor};
use chrono::{DateTime, Utc};
use super::{TrialData, TrialStatus};
use super::oauth_sheets::{OAuthManager as SheetsOAuthManager, UserInfo as SheetsUserInfo};
use crate::services::license::trial::TRIAL_MINUTES;

const SPREADSHEET_ID: &str = "16q3Fj9uB51YLzMuomQxLbC28oVwp7iDjaDIEOsXvn-c";
const SHEET_NAME: &str = "AutoTrans_Licenses";

pub struct GoogleSheetsService {
    oauth_manager: SheetsOAuthManager,
}

#[allow(dead_code)] // Sheets methods reserved for future license sync integration
impl GoogleSheetsService {
    pub fn new() -> Result<Self, String> {
        let oauth_manager = SheetsOAuthManager::new()?;
        Ok(Self { oauth_manager })
    }
    
    /// Initialize Sheets API client
    async fn create_sheets_client(&self) -> Result<Sheets<hyper_rustls::HttpsConnector<hyper_util::client::legacy::connect::HttpConnector>>, String> {
        let auth = self.oauth_manager.create_authenticator().await?;
        
        let https = HttpsConnectorBuilder::new()
            .with_native_roots()
            .map_err(|e| format!("Failed to create HTTPS connector: {}", e))?
            .https_or_http()
            .enable_http1()
            .build();
        
        let client = Client::builder(TokioExecutor::new()).build(https);
        let hub = Sheets::new(client, auth);
        
        Ok(hub)
    }
    
    /// Check if user is authorized
    pub fn is_authorized(&self) -> bool {
        self.oauth_manager.is_authorized()
    }
    
    /// Trigger OAuth flow (will open browser)
    pub async fn authorize(&self) -> Result<(), String> {
        self.oauth_manager.authorize().await
    }
    
    /// Get user email from OAuth
    pub async fn get_user_email(&self) -> Result<String, String> {
        self.oauth_manager.get_user_email().await
    }
    
    /// Get user info (email, name, picture) from OAuth
    pub async fn get_user_info(&self) -> Result<SheetsUserInfo, String> {
        self.oauth_manager.get_user_info().await
    }
    
    /// Logout (delete tokens)
    pub async fn logout(&self) -> Result<(), String> {
        self.oauth_manager.logout().await
    }
    
    /// Write auto trial data to Sheet (first install)
    pub async fn write_auto_trial(&self, hardware_id: &str) -> Result<(), String> {
        log::info!("📝 SHEETS: Writing auto trial - HW: {}", hardware_id);
        
        let sheets = self.create_sheets_client().await?;
        
        let now = Utc::now();
        let end = now + chrono::Duration::minutes(TRIAL_MINUTES);
        
        let values = ValueRange {
            values: Some(vec![
                vec![
                    now.format("%Y-%m-%d %H:%M:%S").to_string().into(),     // A: Timestamp (Start)
                    "".into(),                                               // B: Email (empty)
                    hardware_id.into(),                                      // C: Hardware_ID
                    "".into(),                                               // D: Key (empty)
                    end.format("%Y-%m-%d %H:%M:%S").to_string().into(),     // E: Expiry_Time
                    "Trial".into(),                                          // F: Status
                    "".into(),                                               // G: Pro_Time (empty)
                    "Auto trial via Rust OAuth".into(),                      // H: Payment_Note
                    get_local_ip().into(),                                   // I: IP Address
                ]
            ]),
            ..Default::default()
        };
        
        let range = format!("{}!A:I", SHEET_NAME);
        
        sheets.spreadsheets()
            .values_append(values, SPREADSHEET_ID, &range)
            .value_input_option("USER_ENTERED")
            .doit()
            .await
            .map_err(|e| format!("Failed to append data: {}", e))?;
        
        log::info!("✅ SHEETS: Auto trial written - End: {}", end);
        Ok(())
    }
    
    /// Check status by hardware ID
    pub async fn check_status_by_hardware(&self, hardware_id: &str) 
        -> Result<Option<SheetTrialData>, String> 
    {
        log::info!("🔍 SHEETS: Checking status for HW: {}", hardware_id);
        
        let sheets = self.create_sheets_client().await?;
        
        let range = format!("{}!A:I", SHEET_NAME);
        
        let result = sheets.spreadsheets()
            .values_get(SPREADSHEET_ID, &range)
            .doit()
            .await
            .map_err(|e| format!("Failed to get data: {}", e))?;
        
        let values = result.1.values.unwrap_or_default();
        
        if values.len() < 2 {
            log::info!("📂 SHEETS: Sheet is empty or only has header");
            return Ok(None);
        }
        
        log::info!("📊 SHEETS: Found {} rows, searching...", values.len() - 1);
        
        // Search for matching hardware_id (column C = index 2)
        for (i, row) in values.iter().enumerate().skip(1) { // Skip header
            if row.len() < 3 {
                continue;
            }
            
            let row_hw_id = row.get(2)
                .and_then(|v| v.as_str())
                .unwrap_or("");
            
            if row_hw_id == hardware_id {
                log::info!("✅ SHEETS: Found at row {}", i + 1);
                
                let data = SheetTrialData {
                    start_date: parse_datetime(row.get(0)),
                    email: get_string(row.get(1)),
                    hardware_id: row_hw_id.to_string(),
                    key: get_string(row.get(3)),
                    end_date: parse_datetime(row.get(4)),
                    status: get_string(row.get(5)).unwrap_or("Trial".to_string()),
                    activated_date: parse_datetime(row.get(6)),
                };
                
                return Ok(Some(data));
            }
        }
        
        log::info!("📂 SHEETS: Hardware not found");
        Ok(None)
    }
    
    /// Write activation request (email + key)
    pub async fn write_activation_request(
        &self,
        email: &str,
        hardware_id: &str,
        key: &str,
    ) -> Result<(), String> {
        log::info!("📝 SHEETS: Writing activation request - Email: {}, Key: {}", email, key);
        
        let sheets = self.create_sheets_client().await?;
        
        let values = ValueRange {
            values: Some(vec![
                vec![
                    Utc::now().format("%Y-%m-%d %H:%M:%S").to_string().into(),
                    email.into(),
                    hardware_id.into(),
                    key.into(),
                    "".into(), // Expiry (empty - key không hết hạn)
                    "Trial".into(), // Status (giữ Trial, chưa activate)
                    "".into(), // Pro_Time (empty)
                    "User requested key".into(),
                    get_local_ip().into(),
                ]
            ]),
            ..Default::default()
        };
        
        let range = format!("{}!A:I", SHEET_NAME);
        
        sheets.spreadsheets()
            .values_append(values, SPREADSHEET_ID, &range)
            .value_input_option("USER_ENTERED")
            .doit()
            .await
            .map_err(|e| format!("Failed to append activation request: {}", e))?;
        
        log::info!("✅ SHEETS: Activation request written");
        Ok(())
    }
    
    /// Update pending activation request (overwrite key)
    pub async fn update_pending_activation_request(
        &self,
        hardware_id: &str,
        email: &str,
        new_key: &str,
    ) -> Result<(), String> {
        log::info!("🔄 SHEETS: Updating pending request for HW: {}", hardware_id);
        
        let sheets = self.create_sheets_client().await?;
        
        // Find row index
        let range = format!("{}!A:I", SHEET_NAME);
        let result = sheets.spreadsheets()
            .values_get(SPREADSHEET_ID, &range)
            .doit()
            .await
            .map_err(|e| format!("Failed to get data: {}", e))?;
        
        let values = result.1.values.unwrap_or_default();
        
        let mut row_index = None;
        for (i, row) in values.iter().enumerate().skip(1) {
            if row.len() >= 3 {
                let row_hw = row.get(2).and_then(|v| v.as_str()).unwrap_or("");
                if row_hw == hardware_id {
                    row_index = Some(i + 1); // Sheet rows are 1-indexed
                    break;
                }
            }
        }
        
        let row_num = row_index
            .ok_or("Hardware ID not found in sheet")?;
        
        log::info!("✅ SHEETS: Found at row {}, updating...", row_num);
        
        // Update the row
        let update_values = ValueRange {
            values: Some(vec![
                vec![
                    Utc::now().format("%Y-%m-%d %H:%M:%S").to_string().into(),
                    email.into(),
                    hardware_id.into(),
                    new_key.into(),
                    "".into(),
                    "Trial".into(),
                    "".into(),
                    "Re-registration (overwriting key)".into(),
                    get_local_ip().into(),
                ]
            ]),
            ..Default::default()
        };
        
        let update_range = format!("{}!A{}:I{}", SHEET_NAME, row_num, row_num);
        
        sheets.spreadsheets()
            .values_update(update_values, SPREADSHEET_ID, &update_range)
            .value_input_option("USER_ENTERED")
            .doit()
            .await
            .map_err(|e| format!("Failed to update row: {}", e))?;
        
        log::info!("✅ SHEETS: Row {} updated", row_num);
        Ok(())
    }
    
    /// Update status to Pro after activation
    pub async fn update_pro_status(
        &self,
        email: &str,
        hardware_id: &str,
    ) -> Result<(), String> {
        log::info!("📝 SHEETS: Updating to Pro - Email: {}", email);
        
        let sheets = self.create_sheets_client().await?;
        
        // Find row
        let range = format!("{}!A:I", SHEET_NAME);
        let result = sheets.spreadsheets()
            .values_get(SPREADSHEET_ID, &range)
            .doit()
            .await
            .map_err(|e| format!("Failed to get data: {}", e))?;
        
        let values = result.1.values.unwrap_or_default();
        
        let mut row_index = None;
        for (i, row) in values.iter().enumerate().skip(1) {
            if row.len() >= 3 {
                let row_hw = row.get(2).and_then(|v| v.as_str()).unwrap_or("");
                if row_hw == hardware_id {
                    row_index = Some(i + 1);
                    break;
                }
            }
        }
        
        let row_num = row_index
            .ok_or("Hardware ID not found in sheet")?;
        
        // Update status (F) and pro_time (G)
        let update_values = ValueRange {
            values: Some(vec![
                vec![
                    "Pro".into(),
                    Utc::now().format("%Y-%m-%d %H:%M:%S").to_string().into(),
                ]
            ]),
            ..Default::default()
        };
        
        let update_range = format!("{}!F{}:G{}", SHEET_NAME, row_num, row_num);
        
        sheets.spreadsheets()
            .values_update(update_values, SPREADSHEET_ID, &update_range)
            .value_input_option("USER_ENTERED")
            .doit()
            .await
            .map_err(|e| format!("Failed to update Pro status: {}", e))?;
        
        log::info!("✅ SHEETS: Status updated to Pro at row {}", row_num);
        Ok(())
    }
    
    /// Sync with sheet (find or create trial)
    pub async fn sync_with_sheet(&self, hardware_id: &str) 
        -> Result<SheetSyncResult, String> 
    {
        log::info!("🔍 SHEET SYNC START: HwID={}", &hardware_id[..8.min(hardware_id.len())]);
        
        match self.check_status_by_hardware(hardware_id).await? {
            Some(data) => {
                log::info!("📥 CASE 2: Existing machine - Status: {}", data.status);
                
                let trial_data = TrialData {
                    status: match data.status.as_str() {
                        "Pro" => TrialStatus::Pro,
                        "Pending" => TrialStatus::Pending,
                        _ => TrialStatus::Trial,
                    },
                    hardware_id: data.hardware_id.clone(),
                    created_machine_id: hostname::get()
                        .ok()
                        .and_then(|s| s.into_string().ok())
                        .unwrap_or_else(|| "unknown".to_string()),
                    start_date: data.start_date.unwrap_or_else(Utc::now),
                    end_date: data.end_date.unwrap_or_else(|| Utc::now() + chrono::Duration::minutes(TRIAL_MINUTES)),
                    is_active: true,
                    email: data.email,
                    key: data.key,
                    activated_date: data.activated_date,
                    start_time: None,
                    end_time: None,
                    state: None,
                    remaining_seconds: None,
                };
                
                Ok(SheetSyncResult {
                    success: true,
                    is_new_machine: false,
                    data: Some(trial_data),
                    error_message: None,
                })
            }
            None => {
                log::info!("🆕 CASE 1: New machine - Creating trial");
                
                self.write_auto_trial(hardware_id).await?;
                
                let now = Utc::now();
                let end = now + chrono::Duration::minutes(TRIAL_MINUTES);
                
                let trial_data = TrialData {
                    status: TrialStatus::Trial,
                    hardware_id: hardware_id.to_string(),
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
                };
                
                Ok(SheetSyncResult {
                    success: true,
                    is_new_machine: true,
                    data: Some(trial_data),
                    error_message: None,
                })
            }
        }
    }
}

impl Default for GoogleSheetsService {
    fn default() -> Self {
        Self::new().expect("Failed to create GoogleSheetsService")
    }
}

// Helper structs
#[derive(Debug)]
pub struct SheetTrialData {
    pub start_date: Option<DateTime<Utc>>,
    pub email: Option<String>,
    pub hardware_id: String,
    pub key: Option<String>,
    pub end_date: Option<DateTime<Utc>>,
    pub status: String,
    pub activated_date: Option<DateTime<Utc>>,
}

#[derive(Debug, serde::Serialize, serde::Deserialize)]
pub struct SheetSyncResult {
    pub success: bool,
    pub is_new_machine: bool,
    pub data: Option<TrialData>,
    pub error_message: Option<String>,
}

// Helper functions
fn get_string(value: Option<&serde_json::Value>) -> Option<String> {
    value.and_then(|v| v.as_str()).map(|s| s.to_string()).filter(|s| !s.is_empty())
}

fn parse_datetime(value: Option<&serde_json::Value>) -> Option<DateTime<Utc>> {
    value
        .and_then(|v| v.as_str())
        .and_then(|s| DateTime::parse_from_str(s, "%Y-%m-%d %H:%M:%S").ok())
        .map(|dt| dt.with_timezone(&Utc))
}

fn get_local_ip() -> String {
    // Simple implementation - can be enhanced
    hostname::get()
        .ok()
        .and_then(|h| h.into_string().ok())
        .unwrap_or_else(|| "localhost".to_string())
}
