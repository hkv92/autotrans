pub mod hardware_id;
pub mod encryption;
pub mod trial;
pub mod oauth_new;      // OAuth cho user sign-in (tauri-plugin-oauth)
pub mod oauth_sheets;   // OAuth cho Google Sheets API (yup-oauth2)
pub mod sheets;
pub mod license_key;

pub use hardware_id::{HardwareIdService, HardwareInfo};
pub use encryption::EncryptionService;
pub use trial::{TrialManager, TrialData, TrialStatus};
pub use oauth_new::{OAuthManager, UserInfo};  // User sign-in OAuth
pub use sheets::{GoogleSheetsService, SheetSyncResult};
pub use license_key::LicenseKeyService;
