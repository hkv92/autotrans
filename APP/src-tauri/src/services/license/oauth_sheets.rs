use yup_oauth2::{
    ApplicationSecret, InstalledFlowAuthenticator, InstalledFlowReturnMethod,
};
use hyper_rustls::HttpsConnectorBuilder;
use hyper_util::{client::legacy::Client, rt::TokioExecutor};
use std::path::PathBuf;
use tokio::fs;

const TOKEN_CACHE_FILE: &str = "google_oauth_token.json";

/// OAuth 2.0 authenticator for Google Sheets API
pub struct OAuthManager {
    token_cache_path: PathBuf,
}

#[allow(dead_code)] // OAuth methods reserved for future Google Sheets integration
impl OAuthManager {
    pub fn new() -> Result<Self, String> {
        let app_data = dirs::config_dir()
            .ok_or("Failed to get app data directory")?;
        
        let data_dir = app_data.join("com.hokha.autotrans");
        if !data_dir.exists() {
            std::fs::create_dir_all(&data_dir)
                .map_err(|e| format!("Failed to create data directory: {}", e))?;
        }
        
        let token_cache_path = data_dir.join(TOKEN_CACHE_FILE);
        
        Ok(Self { token_cache_path })
    }
    
    /// Get OAuth credentials from embedded client_secret.json
    fn get_client_secret() -> Result<ApplicationSecret, String> {
        // Option 1: Embed at compile time (recommended for production)
        const CLIENT_SECRET_JSON: &str = include_str!("../../../secrets/client_secret.json");
        
        // Parse wrapper structure (Google OAuth format)
        #[derive(serde::Deserialize)]
        struct ClientSecretFile {
            #[serde(alias = "web")]
            #[serde(alias = "installed")]
            web: ApplicationSecret,
        }
        
        let file: ClientSecretFile = serde_json::from_str(CLIENT_SECRET_JSON)
            .map_err(|e| format!("Failed to parse client_secret.json: {}", e))?;
        
        Ok(file.web)
        
        // Option 2: Load from file (for development)
        // let path = PathBuf::from("secrets/client_secret.json");
        // let content = std::fs::read_to_string(&path)
        //     .map_err(|e| format!("Failed to read client_secret.json: {}", e))?;
        // let secret: ApplicationSecret = serde_json::from_str(&content)
        //     .map_err(|e| format!("Failed to parse client_secret.json: {}", e))?;
        // Ok(secret)
    }
    
    /// Create authenticator (handles OAuth flow + token refresh)
    pub async fn create_authenticator(&self) -> Result<yup_oauth2::authenticator::Authenticator<hyper_rustls::HttpsConnector<hyper_util::client::legacy::connect::HttpConnector>>, String> {
        let secret = Self::get_client_secret()?;
        
        // Create HTTPS connector
        let https = HttpsConnectorBuilder::new()
            .with_native_roots()
            .map_err(|e| format!("Failed to create HTTPS connector: {}", e))?
            .https_or_http()
            .enable_http1()
            .build();
        
        // Create hyper client
        let client = Client::builder(TokioExecutor::new()).build(https);
        
        // Build authenticator
        let auth = InstalledFlowAuthenticator::builder(
            secret,
            InstalledFlowReturnMethod::HTTPRedirect,
        )
        .persist_tokens_to_disk(&self.token_cache_path)
        .hyper_client(client)
        .build()
        .await
        .map_err(|e| format!("Failed to create authenticator: {}", e))?;
        
        Ok(auth)
    }
    
    /// Check if user has already authorized (token exists)
    pub fn is_authorized(&self) -> bool {
        self.token_cache_path.exists()
    }
    
    /// Delete stored tokens (logout)
    pub async fn logout(&self) -> Result<(), String> {
        if self.token_cache_path.exists() {
            fs::remove_file(&self.token_cache_path)
                .await
                .map_err(|e| format!("Failed to delete token cache: {}", e))?;
        }
        Ok(())
    }
    
    /// Get token cache file path
    pub fn get_token_path(&self) -> &PathBuf {
        &self.token_cache_path
    }
    
    /// Trigger OAuth flow with all required scopes
    /// This will open browser for user to authorize
    pub async fn authorize(&self) -> Result<(), String> {
        let auth = self.create_authenticator().await?;
        
        // Request all scopes at once (email + spreadsheets)
        let scopes = &[
            "https://www.googleapis.com/auth/userinfo.email",
            "https://www.googleapis.com/auth/userinfo.profile",
            "https://www.googleapis.com/auth/spreadsheets",
        ];
        
        auth.token(scopes)
            .await
            .map_err(|e| format!("Failed to authorize: {}", e))?;
        
        Ok(())
    }
    
    /// Get user email from OAuth token
    pub async fn get_user_email(&self) -> Result<String, String> {
        if !self.is_authorized() {
            return Err("Not authorized. Call authorize() first.".to_string());
        }
        
        let auth = self.create_authenticator().await?;
        
        // Get access token
        let token = auth
            .token(&["https://www.googleapis.com/auth/userinfo.email"])
            .await
            .map_err(|e| format!("Failed to get token: {}", e))?;
        
        // Call Google UserInfo API
        let client = reqwest::Client::new();
        let response = client
            .get("https://www.googleapis.com/oauth2/v2/userinfo")
            .bearer_auth(token.token().ok_or("No access token")?)
            .send()
            .await
            .map_err(|e| format!("Failed to get user info: {}", e))?;
        
        let user_info: serde_json::Value = response
            .json()
            .await
            .map_err(|e| format!("Failed to parse user info: {}", e))?;
        
        user_info
            .get("email")
            .and_then(|v| v.as_str())
            .map(|s| s.to_string())
            .ok_or("Email not found in user info".to_string())
    }
    
    /// Get user info (email, name, picture) from OAuth token
    pub async fn get_user_info(&self) -> Result<UserInfo, String> {
        if !self.is_authorized() {
            return Err("Not authorized. Call authorize() first.".to_string());
        }
        
        let auth = self.create_authenticator().await?;
        
        let token = auth
            .token(&[
                "https://www.googleapis.com/auth/userinfo.email",
                "https://www.googleapis.com/auth/userinfo.profile",
            ])
            .await
            .map_err(|e| format!("Failed to get token: {}", e))?;
        
        let client = reqwest::Client::new();
        let response = client
            .get("https://www.googleapis.com/oauth2/v2/userinfo")
            .bearer_auth(token.token().ok_or("No access token")?)
            .send()
            .await
            .map_err(|e| format!("Failed to get user info: {}", e))?;
        
        let user_info: serde_json::Value = response
            .json()
            .await
            .map_err(|e| format!("Failed to parse user info: {}", e))?;
        
        Ok(UserInfo {
            email: user_info
                .get("email")
                .and_then(|v| v.as_str())
                .unwrap_or("")
                .to_string(),
            name: user_info
                .get("name")
                .and_then(|v| v.as_str())
                .map(|s| s.to_string()),
            picture: user_info
                .get("picture")
                .and_then(|v| v.as_str())
                .map(|s| s.to_string()),
        })
    }
}

#[derive(Debug, serde::Serialize, serde::Deserialize)]
#[allow(dead_code)]
pub struct UserInfo {
    pub email: String,
    pub name: Option<String>,
    pub picture: Option<String>,
}

impl Default for OAuthManager {
    fn default() -> Self {
        Self::new().expect("Failed to create OAuthManager")
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    
    #[test]
    fn test_oauth_manager_creation() {
        let manager = OAuthManager::new().unwrap();
        assert!(manager.token_cache_path.to_string_lossy().contains("com.hokha.autotrans"));
    }
    
    #[tokio::test]
    async fn test_get_client_secret() {
        // This test requires client_secret.json to exist
        let result = OAuthManager::get_client_secret();
        // Will fail if file doesn't exist - that's expected in dev
        println!("Client secret result: {:?}", result.is_ok());
    }
}
