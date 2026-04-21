use std::path::PathBuf;
use tokio::fs;
use serde::{Deserialize, Serialize};

const TOKEN_CACHE_FILE: &str = "google_oauth_token.json";

/// OAuth 2.0 manager using tauri-plugin-oauth
pub struct OAuthManager {
    token_cache_path: PathBuf,
    client_id: String,
    client_secret: String,
}

#[derive(Debug, Serialize, Deserialize, Clone)]
pub struct UserInfo {
    pub email: String,
    pub name: Option<String>,
    pub picture: Option<String>,
}

#[derive(Debug, Serialize, Deserialize)]
struct TokenCache {
    access_token: String,
    refresh_token: Option<String>,
    expires_at: Option<i64>,
    user_info: Option<UserInfo>,
}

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
        
        // Load client credentials from embedded file
        let client_secret_json = include_str!("../../../secrets/client_secret.json");
        
        #[derive(Deserialize)]
        struct ClientSecretFile {
            #[serde(alias = "web")]
            #[serde(alias = "installed")]
            installed: ClientCredentials,
        }
        
        #[derive(Deserialize)]
        struct ClientCredentials {
            client_id: String,
            client_secret: String,
        }
        
        let file: ClientSecretFile = serde_json::from_str(client_secret_json)
            .map_err(|e| format!("Failed to parse client_secret.json: {}", e))?;
        
        Ok(Self {
            token_cache_path,
            client_id: file.installed.client_id,
            client_secret: file.installed.client_secret,
        })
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
    
    /// Save tokens to cache
    async fn save_tokens(&self, cache: &TokenCache) -> Result<(), String> {
        let json = serde_json::to_string_pretty(cache)
            .map_err(|e| format!("Failed to serialize tokens: {}", e))?;
        
        fs::write(&self.token_cache_path, json)
            .await
            .map_err(|e| format!("Failed to write token cache: {}", e))?;
        
        Ok(())
    }
    
    /// Load tokens from cache
    async fn load_tokens(&self) -> Result<TokenCache, String> {
        let json = fs::read_to_string(&self.token_cache_path)
            .await
            .map_err(|e| format!("Failed to read token cache: {}", e))?;
        
        serde_json::from_str(&json)
            .map_err(|e| format!("Failed to parse token cache: {}", e))
    }
    
    /// Exchange authorization code for tokens
    pub async fn exchange_code(&self, code: &str, redirect_uri: &str) -> Result<UserInfo, String> {
        log::info!("🔄 Exchanging authorization code for tokens...");
        
        // Exchange code for access token
        let client = reqwest::Client::new();
        let params = [
            ("code", code),
            ("client_id", &self.client_id),
            ("client_secret", &self.client_secret),
            ("redirect_uri", redirect_uri),
            ("grant_type", "authorization_code"),
        ];
        
        let response = client
            .post("https://oauth2.googleapis.com/token")
            .form(&params)
            .send()
            .await
            .map_err(|e| format!("Token exchange request failed: {}", e))?;
        
        if !response.status().is_success() {
            let error_text = response.text().await.unwrap_or_default();
            log::error!("❌ Token exchange failed: {}", error_text);
            return Err(format!("Token exchange failed: {}", error_text));
        }
        
        let token_response: serde_json::Value = response
            .json()
            .await
            .map_err(|e| format!("Failed to parse token response: {}", e))?;
        
        let access_token = token_response["access_token"]
            .as_str()
            .ok_or("No access token in response")?
            .to_string();
        
        let refresh_token = token_response["refresh_token"]
            .as_str()
            .map(|s| s.to_string());
        
        let expires_in = token_response["expires_in"]
            .as_i64()
            .unwrap_or(3600);
        
        let expires_at = chrono::Utc::now().timestamp() + expires_in;
        
        log::info!("✅ Tokens received, fetching user info...");
        
        // Get user info
        let user_info = self.fetch_user_info(&access_token).await?;
        
        // Save to cache
        let cache = TokenCache {
            access_token,
            refresh_token,
            expires_at: Some(expires_at),
            user_info: Some(user_info.clone()),
        };
        
        self.save_tokens(&cache).await?;
        
        log::info!("✅ User info cached: {}", user_info.email);
        
        Ok(user_info)
    }
    
    /// Fetch user info from Google API
    async fn fetch_user_info(&self, access_token: &str) -> Result<UserInfo, String> {
        let client = reqwest::Client::new();
        let response = client
            .get("https://www.googleapis.com/oauth2/v2/userinfo")
            .bearer_auth(access_token)
            .send()
            .await
            .map_err(|e| format!("Failed to get user info: {}", e))?;
        
        if !response.status().is_success() {
            let error_text = response.text().await.unwrap_or_default();
            return Err(format!("User info request failed: {}", error_text));
        }
        
        let user_data: serde_json::Value = response
            .json()
            .await
            .map_err(|e| format!("Failed to parse user info: {}", e))?;
        
        Ok(UserInfo {
            email: user_data["email"]
                .as_str()
                .ok_or("No email in user info")?
                .to_string(),
            name: user_data["name"]
                .as_str()
                .map(|s| s.to_string()),
            picture: user_data["picture"]
                .as_str()
                .map(|s| s.to_string()),
        })
    }
    
    /// Get cached user info
    pub async fn get_user_info(&self) -> Result<UserInfo, String> {
        let cache = self.load_tokens().await?;
        cache.user_info.ok_or("No user info in cache".to_string())
    }
    
    /// Get cached user email
    pub async fn get_user_email(&self) -> Result<String, String> {
        let user_info = self.get_user_info().await?;
        Ok(user_info.email)
    }
    
    /// Get client ID for OAuth URL
    pub fn get_client_id(&self) -> &str {
        &self.client_id
    }
    
    /// Build Google OAuth URL
    #[allow(dead_code)]
    pub fn build_auth_url(&self, redirect_uri: &str, state: &str) -> String {
        let scopes = vec![
            "openid",
            "email",
            "profile",
            "https://www.googleapis.com/auth/spreadsheets",
        ];
        
        let scope = scopes.join(" ");
        
        format!(
            "https://accounts.google.com/o/oauth2/v2/auth?\
             client_id={}&\
             redirect_uri={}&\
             response_type=code&\
             scope={}&\
             access_type=offline&\
             state={}",
            urlencoding::encode(&self.client_id),
            urlencoding::encode(redirect_uri),
            urlencoding::encode(&scope),
            urlencoding::encode(state)
        )
    }
}

impl Default for OAuthManager {
    fn default() -> Self {
        Self::new().expect("Failed to create OAuthManager")
    }
}
