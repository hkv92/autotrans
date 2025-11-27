# 🚀 AutoTrans → Tauri + React Migration Plan

**Dự án**: Chuyển AutoTrans từ WPF sang Tauri + React  
**Reference**: VoiceTypr architecture  
**Timeline**: 4 tuần (20 ngày làm việc)  
**Ngày tạo**: 2025-11-26

---

## 📋 MỤC LỤC

1. [Tổng quan dự án](#tổng-quan-dự-án)
2. [Phase 0: Chuẩn bị](#phase-0-chuẩn-bị-3-5-ngày)
3. [Phase 1: Core Backend](#phase-1-core-backend-4-5-ngày)
4. [Phase 2: Features](#phase-2-features-5-6-ngày)
5. [Phase 3: UI Implementation](#phase-3-ui-implementation-4-5-ngày)
6. [Phase 4: Testing & Launch](#phase-4-testing--launch-3-4-ngày)
7. [Risk Management](#risk-management)
8. [Rollback Plan](#rollback-plan)

---

## 🎯 TỔNG QUAN DỰ ÁN

### **Mục tiêu**
Migrate AutoTrans từ WPF C# sang Tauri + React để:
- ✅ Giảm RAM: 81MB → ~40MB
- ✅ Giảm binary size: 50MB → ~15MB  
- ✅ Tăng tốc startup: 2-3s → <1s
- ✅ Cross-platform: Windows + macOS + Linux
- ✅ Modern development experience

### **Tech Stack Mới**
```
Frontend: React 19 + TypeScript + Tailwind CSS + shadcn/ui
Backend:  Rust + Tauri v2
State:    Zustand (client state)
Storage:  tauri-plugin-store (settings)
Hotkey:   tauri-plugin-global-shortcut
```

### **Scope**
```
✅ Translation service (Google Translate API)
✅ Global hotkey system
✅ Clipboard monitoring
✅ License system (Trial + Pro)
✅ Settings management
✅ System tray integration
✅ Translation popup window
```

### **Out of Scope (Phase 1)**
```
❌ macOS version (Phase 2)
❌ Linux version (Phase 2)
❌ Advanced AI features
❌ Cloud sync
```

---

## 🔧 PHASE 0: CHUẨN BỊ (3-5 ngày)

### **Mục tiêu**
- Setup môi trường development
- Học Rust + Tauri basics
- Study VoiceTypr codebase
- Prepare project structure

---

### **Day 0.1-0.2: Environment Setup**

#### **Tasks**
```bash
□ Install Rust toolchain
  rustup-init.exe (Windows)
  rustup default stable
  rustup update

□ Install Node.js + pnpm
  Node.js v20+ LTS
  npm install -g pnpm

□ Install development tools
  VS Code
  rust-analyzer extension
  Tauri CLI: cargo install tauri-cli

□ Install Windows build dependencies
  Visual Studio Build Tools 2022
  Windows 10 SDK

□ Verify installations
  rustc --version
  cargo --version
  node --version
  pnpm --version
```

#### **Testing Checklist**
```bash
✓ Rust compiler works: cargo new test-project && cd test-project && cargo build
✓ Node.js works: node --version
✓ pnpm works: pnpm --version
✓ VS Code opens: code .
```

#### **Deliverables**
- [ ] Development environment ready
- [ ] All tools installed và verified

---

### **Day 0.3: Learning Phase**

#### **Tasks**
```bash
□ Rust basics (3 giờ)
  - Ownership & borrowing
  - Error handling (Result<T, E>)
  - Async/await
  - Structs & enums
  
□ Tauri basics (3 giờ)
  - Commands pattern
  - Events system
  - Window management
  - State management
  
□ React refresh (2 giờ)
  - Hooks (useState, useEffect, useCallback)
  - Context API
  - TypeScript types
```

#### **Learning Resources**
```
Rust:
  - https://doc.rust-lang.org/book/ (Chapters 1-10)
  - Rust by Example: https://doc.rust-lang.org/rust-by-example/

Tauri:
  - https://tauri.app/v1/guides/
  - https://tauri.app/v1/guides/features/command

React:
  - https://react.dev/learn
```

#### **Testing Checklist**
```bash
✓ Complete Rust Book exercises Chapter 1-5
✓ Create simple Tauri app với command
✓ Build VoiceTypr project successfully
```

#### **Deliverables**
- [ ] Hiểu Rust ownership & error handling
- [ ] Hiểu Tauri commands và events
- [ ] VoiceTypr build thành công

---

### **Day 0.4-0.5: Project Analysis & Planning**

#### **Tasks**
```bash
□ Study VoiceTypr codebase (4 giờ)
  Read: src-tauri/src/lib.rs
  Read: src-tauri/src/commands/*.rs
  Read: src/components/HotkeyInput.tsx
  Read: src/state/store.ts
  
□ Analyze AutoTrans features (2 giờ)
  List all features
  Map features to Tauri commands
  Identify reusable VoiceTypr components
  
□ Create project structure (2 giờ)
  Design folder layout
  Plan component hierarchy
  Design state management
```

#### **Deliverables**
- [ ] VoiceTypr codebase understood
- [ ] Feature mapping completed
- [ ] Project structure designed

---

### **Phase 0 Exit Criteria**
```
✓ Development environment fully functional
✓ Basic Rust + Tauri knowledge acquired
✓ VoiceTypr codebase analyzed
✓ Project structure designed
✓ Ready to start coding
```

---

## 🏗️ PHASE 1: CORE BACKEND (4-5 ngày)

### **Mục tiêu**
- Initialize Tauri project
- Setup core backend services
- Implement settings management
- Implement license system

---

### **Day 1.1: Project Initialization**

#### **Tasks**
```bash
□ Create Tauri project
  cd C:\Users\hokha\Desktop\autotrans
  mkdir autotrans-tauri && cd autotrans-tauri
  pnpm create tauri-app

  Options:
    - Framework: React
    - TypeScript: Yes
    - Package manager: pnpm

□ Configure Tauri
  Edit: src-tauri/tauri.conf.json
    - App name: AutoTrans
    - Window title: AutoTrans
    - Window size: 420x300
    - Icon: Copy from old project

□ Setup dependencies
  Backend (Cargo.toml):
    tauri = { version = "2", features = ["tray-icon"] }
    tauri-plugin-store = "2"
    tauri-plugin-global-shortcut = "2"
    tauri-plugin-shell = "2"
    reqwest = { version = "0.12", features = ["json"] }
    serde = { version = "1", features = ["derive"] }
    serde_json = "1"
    tokio = { version = "1", features = ["full"] }
    sha2 = "0.10"
    aes-gcm = "0.10"
    base64 = "0.22"
    sysinfo = "0.36"
    
  Frontend (package.json):
    @tauri-apps/api
    @tauri-apps/plugin-store
    @tauri-apps/plugin-global-shortcut
    @tauri-apps/plugin-shell
    react 19
    zustand
    tailwindcss
    @radix-ui/* (shadcn/ui dependencies)

□ Copy VoiceTypr UI components
  Copy: voicetypr/src/components/ui/* → autotrans-tauri/src/components/ui/
  Copy: voicetypr/src/lib/utils.ts → autotrans-tauri/src/lib/utils.ts
  Copy: voicetypr/tailwind.config.js → autotrans-tauri/tailwind.config.js
```

#### **Testing Checklist**
```bash
✓ Project builds successfully: pnpm tauri dev
✓ Window opens with correct size
✓ All dependencies install without errors
✓ UI components import successfully
```

#### **Deliverables**
- [ ] Tauri project initialized
- [ ] Dependencies configured
- [ ] VoiceTypr UI components copied
- [ ] Project builds and runs

---

### **Day 1.2: Settings Service**

#### **Tasks - Backend (Rust)**
```rust
// src-tauri/src/services/settings.rs

use serde::{Deserialize, Serialize};
use tauri_plugin_store::StoreExt;

#[derive(Serialize, Deserialize, Clone)]
pub struct Settings {
    pub language1: String,           // "vi"
    pub language2: String,           // "en"
    pub hotkey: String,              // "CommandOrControl+Shift+D"
    pub remember_position: bool,     // true/false
    pub popup_position: Option<(f64, f64)>, // (x, y)
    pub auto_paste: bool,            // true/false
    pub timeout_ms: u32,             // 5000
}

impl Default for Settings {
    fn default() -> Self {
        Self {
            language1: "vi".to_string(),
            language2: "en".to_string(),
            hotkey: "CommandOrControl+Shift+D".to_string(),
            remember_position: true,
            popup_position: None,
            auto_paste: true,
            timeout_ms: 5000,
        }
    }
}

// src-tauri/src/commands/settings.rs

#[tauri::command]
pub async fn get_settings(app: AppHandle) -> Result<Settings, String> {
    let store = app.store("settings").map_err(|e| e.to_string())?;
    
    // Load settings from store
    let settings = Settings {
        language1: store
            .get("language1")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| Settings::default().language1),
        language2: store
            .get("language2")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| Settings::default().language2),
        hotkey: store
            .get("hotkey")
            .and_then(|v| v.as_str().map(|s| s.to_string()))
            .unwrap_or_else(|| Settings::default().hotkey),
        remember_position: store
            .get("remember_position")
            .and_then(|v| v.as_bool())
            .unwrap_or(true),
        popup_position: store.get("popup_position").and_then(|v| {
            if let Some(arr) = v.as_array() {
                if arr.len() == 2 {
                    let x = arr[0].as_f64()?;
                    let y = arr[1].as_f64()?;
                    Some((x, y))
                } else {
                    None
                }
            } else {
                None
            }
        }),
        auto_paste: store
            .get("auto_paste")
            .and_then(|v| v.as_bool())
            .unwrap_or(true),
        timeout_ms: store
            .get("timeout_ms")
            .and_then(|v| v.as_u64().map(|n| n as u32))
            .unwrap_or(5000),
    };
    
    Ok(settings)
}

#[tauri::command]
pub async fn save_settings(app: AppHandle, settings: Settings) -> Result<(), String> {
    let store = app.store("settings").map_err(|e| e.to_string())?;
    
    store.set("language1", serde_json::json!(settings.language1));
    store.set("language2", serde_json::json!(settings.language2));
    store.set("hotkey", serde_json::json!(settings.hotkey));
    store.set("remember_position", serde_json::json!(settings.remember_position));
    store.set("auto_paste", serde_json::json!(settings.auto_paste));
    store.set("timeout_ms", serde_json::json!(settings.timeout_ms));
    
    if let Some((x, y)) = settings.popup_position {
        store.set("popup_position", serde_json::json!([x, y]));
    }
    
    store.save().map_err(|e| e.to_string())?;
    
    Ok(())
}
```

#### **Tasks - Frontend (React)**
```tsx
// src/hooks/useSettings.ts

import { invoke } from "@tauri-apps/api/core";
import { create } from "zustand";

interface Settings {
  language1: string;
  language2: string;
  hotkey: string;
  remember_position: boolean;
  popup_position: [number, number] | null;
  auto_paste: boolean;
  timeout_ms: number;
}

interface SettingsStore {
  settings: Settings | null;
  loading: boolean;
  loadSettings: () => Promise<void>;
  updateSettings: (settings: Partial<Settings>) => Promise<void>;
}

export const useSettings = create<SettingsStore>((set, get) => ({
  settings: null,
  loading: false,

  loadSettings: async () => {
    set({ loading: true });
    try {
      const settings = await invoke<Settings>("get_settings");
      set({ settings, loading: false });
    } catch (error) {
      console.error("Failed to load settings:", error);
      set({ loading: false });
    }
  },

  updateSettings: async (updates: Partial<Settings>) => {
    const current = get().settings;
    if (!current) return;

    const newSettings = { ...current, ...updates };
    
    try {
      await invoke("save_settings", { settings: newSettings });
      set({ settings: newSettings });
    } catch (error) {
      console.error("Failed to save settings:", error);
      throw error;
    }
  },
}));
```

#### **Testing Checklist**
```bash
✓ Manual Test:
  1. pnpm tauri dev
  2. Kiểm tra settings load correctly
  3. Thay đổi settings và save
  4. Restart app, verify settings persist
  
✓ Unit Test (Rust):
  #[cfg(test)]
  mod tests {
      #[test]
      fn test_default_settings() {
          let settings = Settings::default();
          assert_eq!(settings.language1, "vi");
          assert_eq!(settings.language2, "en");
      }
  }

✓ Expected Results:
  - Settings load with defaults
  - Settings save successfully
  - Settings persist after restart
  - No errors in console
```

#### **Deliverables**
- [ ] Settings service implemented (Rust)
- [ ] Settings hook implemented (React)
- [ ] Settings persist correctly
- [ ] All tests pass

---

### **Day 1.3-1.4: License System**

#### **Tasks - Backend (Rust)**
```rust
// src-tauri/src/services/license/hardware_id.rs

use sysinfo::{System, SystemExt};
use sha2::{Sha256, Digest};

pub struct HardwareIdService;

impl HardwareIdService {
    pub fn get_hardware_id() -> String {
        let mut sys = System::new_all();
        sys.refresh_all();
        
        // Collect hardware info
        let cpu_id = sys.global_cpu_info().brand().to_string();
        let total_memory = sys.total_memory().to_string();
        let os_version = System::os_version().unwrap_or_default();
        
        // Combine and hash
        let combined = format!("{}-{}-{}", cpu_id, total_memory, os_version);
        let mut hasher = Sha256::new();
        hasher.update(combined.as_bytes());
        let result = hasher.finalize();
        
        format!("{:x}", result)[..16].to_string() // First 16 chars
    }
}

// src-tauri/src/services/license/encryption.rs

use aes_gcm::{
    aead::{Aead, KeyInit, OsRng},
    Aes256Gcm, Nonce,
};
use base64::{Engine as _, engine::general_purpose};

pub struct EncryptionService {
    key: [u8; 32],
}

impl EncryptionService {
    pub fn new(password: &str) -> Self {
        // Derive key from password (simple version)
        let mut key = [0u8; 32];
        let password_bytes = password.as_bytes();
        for (i, byte) in password_bytes.iter().enumerate() {
            if i >= 32 { break; }
            key[i] = *byte;
        }
        
        Self { key }
    }
    
    pub fn encrypt(&self, plaintext: &str) -> Result<String, String> {
        let cipher = Aes256Gcm::new(&self.key.into());
        let nonce = Nonce::from_slice(b"unique nonce"); // In production: random nonce
        
        let ciphertext = cipher
            .encrypt(nonce, plaintext.as_bytes())
            .map_err(|e| format!("Encryption error: {}", e))?;
        
        Ok(general_purpose::STANDARD.encode(ciphertext))
    }
    
    pub fn decrypt(&self, ciphertext: &str) -> Result<String, String> {
        let cipher = Aes256Gcm::new(&self.key.into());
        let nonce = Nonce::from_slice(b"unique nonce");
        
        let decoded = general_purpose::STANDARD
            .decode(ciphertext)
            .map_err(|e| format!("Base64 decode error: {}", e))?;
        
        let plaintext = cipher
            .decrypt(nonce, decoded.as_ref())
            .map_err(|e| format!("Decryption error: {}", e))?;
        
        String::from_utf8(plaintext)
            .map_err(|e| format!("UTF-8 error: {}", e))
    }
}

// src-tauri/src/services/license/trial.rs

use serde::{Deserialize, Serialize};
use chrono::{DateTime, Utc, Duration};

#[derive(Serialize, Deserialize, Clone)]
pub struct TrialInfo {
    pub hardware_id: String,
    pub started_at: DateTime<Utc>,
    pub expires_at: DateTime<Utc>,
    pub days_remaining: i64,
    pub is_expired: bool,
}

pub struct TrialManager {
    encryption: EncryptionService,
}

impl TrialManager {
    pub fn new(encryption: EncryptionService) -> Self {
        Self { encryption }
    }
    
    pub fn start_trial(&self, store: &Store) -> Result<TrialInfo, String> {
        let hardware_id = HardwareIdService::get_hardware_id();
        let started_at = Utc::now();
        let expires_at = started_at + Duration::days(7); // 7-day trial
        
        let trial = TrialInfo {
            hardware_id: hardware_id.clone(),
            started_at,
            expires_at,
            days_remaining: 7,
            is_expired: false,
        };
        
        // Encrypt and save
        let json = serde_json::to_string(&trial)
            .map_err(|e| format!("JSON error: {}", e))?;
        let encrypted = self.encryption.encrypt(&json)?;
        
        store.set("trial_data", serde_json::json!(encrypted));
        store.save().map_err(|e| e.to_string())?;
        
        Ok(trial)
    }
    
    pub fn check_trial(&self, store: &Store) -> Result<TrialInfo, String> {
        // Load encrypted trial data
        let encrypted = store
            .get("trial_data")
            .and_then(|v| v.as_str())
            .ok_or("No trial data found")?;
        
        // Decrypt
        let json = self.encryption.decrypt(encrypted)?;
        let mut trial: TrialInfo = serde_json::from_str(&json)
            .map_err(|e| format!("JSON parse error: {}", e))?;
        
        // Verify hardware ID
        let current_hw_id = HardwareIdService::get_hardware_id();
        if trial.hardware_id != current_hw_id {
            return Err("Hardware ID mismatch".to_string());
        }
        
        // Calculate days remaining
        let now = Utc::now();
        let remaining = trial.expires_at.signed_duration_since(now);
        trial.days_remaining = remaining.num_days();
        trial.is_expired = now > trial.expires_at;
        
        Ok(trial)
    }
}

// src-tauri/src/commands/license.rs

#[tauri::command]
pub async fn start_trial(app: AppHandle) -> Result<TrialInfo, String> {
    let store = app.store("settings").map_err(|e| e.to_string())?;
    let encryption = EncryptionService::new("autotrans-secret-key");
    let trial_manager = TrialManager::new(encryption);
    
    trial_manager.start_trial(&store)
}

#[tauri::command]
pub async fn check_trial(app: AppHandle) -> Result<TrialInfo, String> {
    let store = app.store("settings").map_err(|e| e.to_string())?;
    let encryption = EncryptionService::new("autotrans-secret-key");
    let trial_manager = TrialManager::new(encryption);
    
    trial_manager.check_trial(&store)
}

#[tauri::command]
pub async fn activate_pro(
    app: AppHandle,
    phone: String,
    key: String
) -> Result<String, String> {
    // TODO: Implement Google Sheets API call
    // For now, simple validation
    if key.len() < 16 {
        return Err("Invalid key format".to_string());
    }
    
    let store = app.store("settings").map_err(|e| e.to_string())?;
    store.set("pro_activated", serde_json::json!(true));
    store.set("pro_phone", serde_json::json!(phone));
    store.save().map_err(|e| e.to_string())?;
    
    Ok("Activation successful".to_string())
}
```

#### **Testing Checklist**
```bash
✓ Unit Tests (Rust):
  cargo test --package autotrans-tauri
  
  Test cases:
  - test_hardware_id_generation()
  - test_encryption_decryption()
  - test_trial_start()
  - test_trial_check_not_expired()
  - test_trial_check_expired()
  - test_hardware_id_mismatch()

✓ Integration Tests:
  1. Start trial → Verify data saved encrypted
  2. Check trial → Verify days remaining correct
  3. Restart app → Trial persists
  4. Change hardware → Trial fails validation
  5. Expire trial → is_expired = true

✓ Expected Results:
  - Hardware ID consistent
  - Encryption/decryption works
  - Trial data persists
  - Hardware validation works
  - Days calculation correct
```

#### **Deliverables**
- [ ] Hardware ID service implemented
- [ ] Encryption service implemented
- [ ] Trial manager implemented
- [ ] License commands implemented
- [ ] All tests pass

---

### **Day 1.5: Integration & Testing**

#### **Tasks**
```bash
□ Integrate all Phase 1 components
  - Wire up commands in lib.rs
  - Test settings + license interaction
  - Add error handling
  - Add logging

□ Create test scenarios
  Scenario 1: First launch
    1. App starts
    2. Trial auto-starts
    3. Settings load with defaults
    4. Verify trial = 7 days
    
  Scenario 2: Settings persistence
    1. Change settings
    2. Restart app
    3. Verify settings persist
    
  Scenario 3: Trial expiration
    1. Modify trial date to past
    2. Check trial status
    3. Verify is_expired = true
```

#### **Testing Checklist**
```bash
✓ Build tests:
  pnpm tauri build --debug
  - Build succeeds
  - No warnings
  - Executable runs

✓ Runtime tests:
  All test scenarios pass

✓ Code quality:
  cargo clippy -- -D warnings
  cargo fmt --check
```

#### **Deliverables**
- [ ] All Phase 1 components integrated
- [ ] All test scenarios pass
- [ ] No build warnings
- [ ] Code formatted and linted

---

### **Phase 1 Exit Criteria**
```
✓ Tauri project builds successfully
✓ Settings service works (load, save, persist)
✓ License system works (hardware ID, encryption, trial)
✓ All unit tests pass
✓ All integration tests pass
✓ Code quality checks pass
✓ Ready for Phase 2 (Features)
```

---

## ⚡ PHASE 2: FEATURES (5-6 ngày)

### **Mục tiêu**
- Implement translation service
- Implement global hotkey
- Implement clipboard monitoring
- Integrate all features

---

### **Day 2.1-2.2: Translation Service**

#### **Tasks - Backend (Rust)**
```rust
// src-tauri/src/services/translation.rs

use reqwest;
use serde_json::Value;

pub struct TranslationService {
    client: reqwest::Client,
    endpoint: String,
    timeout_ms: u64,
}

impl TranslationService {
    pub fn new(timeout_ms: u64) -> Self {
        Self {
            client: reqwest::Client::new(),
            endpoint: "https://translate.googleapis.com/translate_a/single".to_string(),
            timeout_ms,
        }
    }
    
    pub async fn translate(
        &self,
        text: &str,
        from_lang: &str,
        to_lang: &str
    ) -> Result<String, String> {
        // Handle chunking for large text
        if text.len() > 4500 {
            return self.translate_chunked(text, from_lang, to_lang).await;
        }
        
        let url = format!(
            "{}?client=gtx&sl={}&tl={}&dt=t&q={}",
            self.endpoint,
            from_lang,
            to_lang,
            urlencoding::encode(text)
        );
        
        let response = self.client
            .get(&url)
            .timeout(std::time::Duration::from_millis(self.timeout_ms))
            .send()
            .await
            .map_err(|e| format!("Request error: {}", e))?;
        
        let body = response
            .text()
            .await
            .map_err(|e| format!("Response error: {}", e))?;
        
        Self::parse_response(&body)
    }
    
    async fn translate_chunked(
        &self,
        text: &str,
        from_lang: &str,
        to_lang: &str
    ) -> Result<String, String> {
        // Split into chunks
        let chunks = Self::split_text(text, 4500);
        let mut results = Vec::new();
        
        for chunk in chunks {
            let result = self.translate(&chunk, from_lang, to_lang).await?;
            results.push(result);
        }
        
        Ok(results.join(" "))
    }
    
    fn split_text(text: &str, max_size: usize) -> Vec<String> {
        let mut chunks = Vec::new();
        let mut current = String::new();
        
        for line in text.lines() {
            if current.len() + line.len() > max_size {
                if !current.is_empty() {
                    chunks.push(current.clone());
                    current.clear();
                }
            }
            current.push_str(line);
            current.push('\n');
        }
        
        if !current.is_empty() {
            chunks.push(current);
        }
        
        chunks
    }
    
    fn parse_response(body: &str) -> Result<String, String> {
        let json: Value = serde_json::from_str(body)
            .map_err(|e| format!("JSON parse error: {}", e))?;
        
        // Google Translate response: [[[translated, original, ...]]]
        let translations = json
            .get(0)
            .and_then(|arr| arr.as_array())
            .ok_or("Invalid response format")?;
        
        let mut result = String::new();
        for item in translations {
            if let Some(translated) = item.get(0).and_then(|v| v.as_str()) {
                result.push_str(translated);
            }
        }
        
        Ok(result)
    }
    
    pub async fn detect_language(&self, text: &str) -> Result<String, String> {
        let url = format!(
            "{}?client=gtx&sl=auto&tl=en&dt=t&q={}",
            self.endpoint,
            urlencoding::encode(text)
        );
        
        let response = self.client
            .get(&url)
            .timeout(std::time::Duration::from_millis(self.timeout_ms))
            .send()
            .await
            .map_err(|e| format!("Request error: {}", e))?;
        
        let body = response.text().await.map_err(|e| e.to_string())?;
        let json: Value = serde_json::from_str(&body).map_err(|e| e.to_string())?;
        
        // Language code is in json[2]
        json.get(2)
            .and_then(|v| v.as_str())
            .map(|s| s.to_string())
            .ok_or("Language detection failed".to_string())
    }
}

// src-tauri/src/commands/translation.rs

use crate::services::translation::TranslationService;

#[tauri::command]
pub async fn translate(
    text: String,
    from_lang: String,
    to_lang: String,
    timeout_ms: u64
) -> Result<String, String> {
    let service = TranslationService::new(timeout_ms);
    service.translate(&text, &from_lang, &to_lang).await
}

#[tauri::command]
pub async fn detect_language(text: String, timeout_ms: u64) -> Result<String, String> {
    let service = TranslationService::new(timeout_ms);
    service.detect_language(&text).await
}
```

#### **Testing Checklist**
```bash
✓ Unit Tests:
  #[tokio::test]
  async fn test_translate_short_text() {
      let service = TranslationService::new(5000);
      let result = service.translate("Hello", "en", "vi").await;
      assert!(result.is_ok());
      assert_eq!(result.unwrap(), "Xin chào");
  }
  
  #[tokio::test]
  async fn test_translate_long_text() {
      // Test với text > 4500 chars
  }
  
  #[tokio::test]
  async fn test_detect_language() {
      let service = TranslationService::new(5000);
      let result = service.detect_language("Hello world").await;
      assert_eq!(result.unwrap(), "en");
  }

✓ Integration Tests:
  1. Translate simple text: "Hello" → "Xin chào"
  2. Translate paragraph (500 words)
  3. Translate large text (10000 chars, test chunking)
  4. Detect language: "Xin chào" → "vi"
  5. Handle timeout (5 seconds)
  6. Handle network error

✓ Expected Results:
  - Short text translates correctly
  - Chunking works for large text
  - Language detection accurate
  - Timeout handled gracefully
  - Network errors return error message
```

#### **Deliverables**
- [ ] Translation service implemented
- [ ] Chunking logic works
- [ ] Language detection works
- [ ] All tests pass

---

### **Day 2.3: Global Hotkey**

#### **Tasks - Backend (Rust)**
```rust
// src-tauri/src/commands/hotkey.rs

use tauri_plugin_global_shortcut::{GlobalShortcutExt, Shortcut};

#[tauri::command]
pub async fn register_hotkey(app: AppHandle, shortcut: String) -> Result<(), String> {
    // Parse shortcut string
    let shortcut: Shortcut = shortcut
        .parse()
        .map_err(|e| format!("Invalid shortcut: {}", e))?;
    
    // Get global shortcut manager
    let shortcuts = app.global_shortcut();
    
    // Unregister old shortcut if exists
    let app_state = app.state::<AppState>();
    if let Some(old) = app_state.hotkey.lock().unwrap().clone() {
        let _ = shortcuts.unregister(old);
    }
    
    // Register new shortcut
    shortcuts
        .register(shortcut.clone())
        .map_err(|e| format!("Failed to register: {}", e))?;
    
    // Save to state
    *app_state.hotkey.lock().unwrap() = Some(shortcut);
    
    Ok(())
}

#[tauri::command]
pub async fn unregister_hotkey(app: AppHandle) -> Result<(), String> {
    let app_state = app.state::<AppState>();
    
    if let Some(shortcut) = app_state.hotkey.lock().unwrap().take() {
        app.global_shortcut()
            .unregister(shortcut)
            .map_err(|e| e.to_string())?;
    }
    
    Ok(())
}

// In lib.rs - Setup hotkey listener
pub fn setup_hotkey_handler(app: &AppHandle) {
    let app_clone = app.clone();
    
    app.global_shortcut()
        .on_shortcut(move |_app, shortcut| {
            log::info!("Hotkey triggered: {:?}", shortcut);
            
            // Emit event to frontend
            let _ = app_clone.emit("hotkey-pressed", ());
        })
        .unwrap();
}
```

#### **Tasks - Frontend (React)**
```tsx
// src/components/HotkeyInput.tsx
// Copy from VoiceTypr with minor modifications

import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";
import { useState, useEffect } from "react";

export function HotkeyInput({ value, onChange }: HotkeyInputProps) {
  const [isEditing, setIsEditing] = useState(false);
  const [pendingHotkey, setPendingHotkey] = useState("");
  
  const handleSave = async () => {
    try {
      await invoke("register_hotkey", { shortcut: pendingHotkey });
      onChange(pendingHotkey);
      setIsEditing(false);
    } catch (error) {
      console.error("Failed to register hotkey:", error);
      // Show error toast
    }
  };
  
  // Listen for hotkey press
  useEffect(() => {
    const unlisten = listen("hotkey-pressed", () => {
      // Trigger translation
      handleHotkeyPress();
    });
    
    return () => {
      unlisten.then(fn => fn());
    };
  }, []);
  
  // ... rest of component from VoiceTypr
}
```

#### **Testing Checklist**
```bash
✓ Manual Tests:
  1. Set hotkey: Ctrl+Shift+D
  2. Press hotkey → Verify event triggered
  3. Change hotkey: Ctrl+Shift+T
  4. Press new hotkey → Verify works
  5. Press old hotkey → Verify doesn't trigger
  6. Try system hotkey (Ctrl+C) → Verify error message
  7. Restart app → Verify hotkey persists

✓ Edge Cases:
  - Single modifier key (should fail)
  - No modifier (should fail)
  - Invalid key combination
  - Already registered by another app

✓ Expected Results:
  - Valid hotkeys register successfully
  - Invalid hotkeys show error
  - Only one hotkey active at a time
  - Hotkey survives app restart
  - Event triggers when hotkey pressed
```

#### **Deliverables**
- [ ] Hotkey registration works
- [ ] Hotkey triggers events
- [ ] HotkeyInput component integrated
- [ ] All edge cases handled
- [ ] Manual tests pass

---

### **Day 2.4: Clipboard Monitoring**

#### **Tasks - Backend (Rust)**
```rust
// Add dependency: arboard = "3.6"

// src-tauri/src/services/clipboard.rs

use arboard::Clipboard;
use std::sync::{Arc, Mutex};
use tauri::AppHandle;

pub struct ClipboardService {
    clipboard: Arc<Mutex<Clipboard>>,
}

impl ClipboardService {
    pub fn new() -> Result<Self, String> {
        let clipboard = Clipboard::new()
            .map_err(|e| format!("Failed to initialize clipboard: {}", e))?;
        
        Ok(Self {
            clipboard: Arc::new(Mutex::new(clipboard)),
        })
    }
    
    pub fn get_text(&self) -> Result<String, String> {
        self.clipboard
            .lock()
            .unwrap()
            .get_text()
            .map_err(|e| format!("Failed to get clipboard text: {}", e))
    }
    
    pub fn set_text(&self, text: &str) -> Result<(), String> {
        self.clipboard
            .lock()
            .unwrap()
            .set_text(text)
            .map_err(|e| format!("Failed to set clipboard text: {}", e))
    }
}

// src-tauri/src/commands/clipboard.rs

#[tauri::command]
pub async fn get_clipboard_text() -> Result<String, String> {
    let service = ClipboardService::new()?;
    service.get_text()
}

#[tauri::command]
pub async fn set_clipboard_text(text: String) -> Result<(), String> {
    let service = ClipboardService::new()?;
    service.set_text(&text)
}

// For auto-paste feature
#[tauri::command]
pub async fn paste_text() -> Result<(), String> {
    // TODO: Implement keyboard simulation for Ctrl+V
    // This requires platform-specific code
    #[cfg(target_os = "windows")]
    {
        use enigo::*;
        let mut enigo = Enigo::new();
        enigo.key_down(Key::Control);
        enigo.key_click(Key::Layout('v'));
        enigo.key_up(Key::Control);
    }
    
    Ok(())
}
```

#### **Testing Checklist**
```bash
✓ Manual Tests:
  1. Copy text → get_clipboard_text() → Verify text correct
  2. set_clipboard_text("Hello") → Paste → Verify "Hello"
  3. paste_text() → Verify auto-paste works
  
✓ Integration Test:
  Workflow:
    1. Select text
    2. Press hotkey
    3. Get clipboard → translate → show popup
    4. Auto-paste if enabled

✓ Expected Results:
  - Read clipboard works
  - Write clipboard works
  - Auto-paste works (if feature enabled)
```

#### **Deliverables**
- [ ] Clipboard service implemented
- [ ] Commands work correctly
- [ ] Auto-paste works
- [ ] All tests pass

---

### **Day 2.5-2.6: Feature Integration & Testing**

#### **Tasks**
```bash
□ Integrate all Phase 2 features
  Main workflow:
    1. User selects text
    2. Presses hotkey
    3. App gets clipboard text
    4. Detects language (if needed)
    5. Translates text
    6. Shows translation popup
    7. Auto-pastes (if enabled)

□ Create integration tests
  Test full workflow end-to-end

□ Performance testing
  - Translation speed
  - Hotkey response time
  - Memory usage
```

#### **Integration Test Scenarios**
```bash
Scenario 1: Basic Translation
  1. Copy "Hello world"
  2. Press hotkey
  3. Verify translation popup shows "Xin chào thế giới"
  4. Verify translation time < 1 second

Scenario 2: Auto-detect Language
  1. Copy "Xin chào"
  2. Detect language → "vi"
  3. Translate to English → "Hello"
  
Scenario 3: Large Text
  1. Copy 5000 words article
  2. Press hotkey
  3. Verify chunking works
  4. Verify result correct

Scenario 4: Auto-paste
  1. Enable auto-paste in settings
  2. Copy text, press hotkey
  3. Verify translation pastes automatically

Scenario 5: Error Handling
  1. Disconnect internet
  2. Try translate
  3. Verify error message shown
  4. Reconnect → Retry → Works
```

#### **Performance Benchmarks**
```bash
✓ Metrics:
  - Hotkey response: < 50ms
  - Translation (100 chars): < 500ms
  - Translation (1000 chars): < 1500ms
  - Translation (5000 chars with chunking): < 3000ms
  - Memory usage: < 50MB RAM
  - Startup time: < 1 second

✓ Test with:
  - Task Manager (RAM usage)
  - Stopwatch (response times)
  - Console logs (timings)
```

#### **Deliverables**
- [ ] All features integrated
- [ ] Full workflow works end-to-end
- [ ] All integration tests pass
- [ ] Performance benchmarks met
- [ ] Error handling tested

---

### **Phase 2 Exit Criteria**
```
✓ Translation service works (short + long text)
✓ Hotkey system works and triggers translation
✓ Clipboard monitoring works
✓ Full workflow works end-to-end
✓ All integration tests pass
✓ Performance benchmarks met
✓ Error handling robust
✓ Ready for Phase 3 (UI)
```

---

## 🎨 PHASE 3: UI IMPLEMENTATION (4-5 ngày)

### **Mục tiêu**
- Build main settings window
- Build translation popup window
- Build license dialogs
- Polish UI/UX

---

### **Day 3.1-3.2: Main Settings Window**

#### **Tasks**
```tsx
// src/App.tsx

import { useEffect } from "react";
import { useSettings } from "./hooks/useSettings";
import { SettingsWindow } from "./components/SettingsWindow";
import { listen } from "@tauri-apps/api/event";

export default function App() {
  const { loadSettings } = useSettings();
  
  useEffect(() => {
    // Load settings on mount
    loadSettings();
    
    // Listen for hotkey press
    const unlisten = listen("hotkey-pressed", async () => {
      // Show translation popup
      await showTranslationPopup();
    });
    
    return () => {
      unlisten.then(fn => fn());
    };
  }, []);
  
  return (
    <div className="min-h-screen bg-background">
      <SettingsWindow />
    </div>
  );
}

// src/components/SettingsWindow.tsx

import { Card } from "./ui/card";
import { Label } from "./ui/label";
import { Select } from "./ui/select";
import { Switch } from "./ui/switch";
import { HotkeyInput } from "./HotkeyInput";
import { useSettings } from "../hooks/useSettings";

export function SettingsWindow() {
  const { settings, updateSettings } = useSettings();
  
  if (!settings) return <div>Loading...</div>;
  
  return (
    <div className="p-6 space-y-6">
      <h1 className="text-2xl font-bold">AutoTrans Settings</h1>
      
      {/* Language Selection */}
      <Card className="p-4 space-y-4">
        <div>
          <Label>Language 1</Label>
          <Select
            value={settings.language1}
            onValueChange={(value) => updateSettings({ language1: value })}
          >
            <option value="vi">Vietnamese</option>
            <option value="en">English</option>
            <option value="ja">Japanese</option>
            {/* Add more languages */}
          </Select>
        </div>
        
        <div>
          <Label>Language 2</Label>
          <Select
            value={settings.language2}
            onValueChange={(value) => updateSettings({ language2: value })}
          >
            <option value="en">English</option>
            <option value="vi">Vietnamese</option>
            <option value="ja">Japanese</option>
            {/* Add more languages */}
          </Select>
        </div>
      </Card>
      
      {/* Hotkey Configuration */}
      <Card className="p-4">
        <Label>Translation Hotkey</Label>
        <HotkeyInput
          value={settings.hotkey}
          onChange={(hotkey) => updateSettings({ hotkey })}
          placeholder="Press keys to set hotkey"
        />
      </Card>
      
      {/* Options */}
      <Card className="p-4 space-y-4">
        <div className="flex items-center justify-between">
          <Label>Remember popup position</Label>
          <Switch
            checked={settings.remember_position}
            onCheckedChange={(checked) => 
              updateSettings({ remember_position: checked })
            }
          />
        </div>
        
        <div className="flex items-center justify-between">
          <Label>Auto-paste translation</Label>
          <Switch
            checked={settings.auto_paste}
            onCheckedChange={(checked) => 
              updateSettings({ auto_paste: checked })
            }
          />
        </div>
      </Card>
      
      {/* About */}
      <Card className="p-4">
        <div className="text-sm text-muted-foreground">
          <p>AutoTrans v0.1.0</p>
          <p>Built with Tauri + React</p>
        </div>
      </Card>
    </div>
  );
}
```

#### **Testing Checklist**
```bash
✓ Manual UI Tests:
  1. Window opens correctly (420x300)
  2. All controls render
  3. Language dropdowns work
  4. Hotkey input works (from VoiceTypr component)
  5. Switches toggle correctly
  6. Settings save on change
  7. Settings load on restart

✓ Visual Tests:
  - Layout looks good
  - Spacing consistent
  - Colors match design
  - Dark mode works (if implemented)
  - Responsive to window resize

✓ Accessibility:
  - Tab navigation works
  - Labels readable
  - Keyboard shortcuts work
```

#### **Deliverables**
- [ ] Settings window implemented
- [ ] All controls functional
- [ ] Settings persist
- [ ] UI looks polished
- [ ] All manual tests pass

---

### **Day 3.3: Translation Popup Window**

#### **Tasks - Backend (Rust)**
```rust
// src-tauri/src/windows/popup.rs

use tauri::{AppHandle, Manager, Window};

pub fn create_translation_popup(
    app: &AppHandle,
    translation: String,
    position: Option<(f64, f64)>
) -> Result<Window, String> {
    let window = tauri::WindowBuilder::new(
        app,
        "translation_popup",
        tauri::WindowUrl::App("popup.html".into())
    )
    .title("Translation")
    .inner_size(300.0, 200.0)
    .resizable(false)
    .decorations(false)
    .always_on_top(true)
    .transparent(true)
    .build()
    .map_err(|e| e.to_string())?;
    
    // Set position
    if let Some((x, y)) = position {
        window.set_position(tauri::Position::Physical(
            tauri::PhysicalPosition { x: x as i32, y: y as i32 }
        )).map_err(|e| e.to_string())?;
    } else {
        window.center().map_err(|e| e.to_string())?;
    }
    
    // Send translation to window
    window.emit("translation-result", translation)
        .map_err(|e| e.to_string())?;
    
    Ok(window)
}

// src-tauri/src/commands/popup.rs

#[tauri::command]
pub async fn show_translation_popup(
    app: AppHandle,
    translation: String
) -> Result<(), String> {
    // Get popup position from settings
    let store = app.store("settings").map_err(|e| e.to_string())?;
    let position = store.get("popup_position").and_then(|v| {
        if let Some(arr) = v.as_array() {
            if arr.len() == 2 {
                let x = arr[0].as_f64()?;
                let y = arr[1].as_f64()?;
                Some((x, y))
            } else {
                None
            }
        } else {
            None
        }
    });
    
    // Create popup window
    create_translation_popup(&app, translation, position)?;
    
    Ok(())
}

#[tauri::command]
pub async fn close_translation_popup(app: AppHandle) -> Result<(), String> {
    if let Some(window) = app.get_window("translation_popup") {
        window.close().map_err(|e| e.to_string())?;
    }
    Ok(())
}
```

#### **Tasks - Frontend (React)**
```tsx
// src/windows/TranslationPopup.tsx

import { useEffect, useState } from "react";
import { listen } from "@tauri-apps/api/event";
import { invoke } from "@tauri-apps/api/core";
import { Card } from "../components/ui/card";
import { Button } from "../components/ui/button";
import { Copy, Pin, X } from "lucide-react";

export function TranslationPopup() {
  const [translation, setTranslation] = useState("");
  const [isPinned, setIsPinned] = useState(false);
  
  useEffect(() => {
    const unlisten = listen<string>("translation-result", (event) => {
      setTranslation(event.payload);
    });
    
    return () => {
      unlisten.then(fn => fn());
    };
  }, []);
  
  const handleCopy = async () => {
    await invoke("set_clipboard_text", { text: translation });
    // Show toast: "Copied!"
  };
  
  const handlePin = () => {
    setIsPinned(!isPinned);
    // TODO: Disable always-on-top if unpinned
  };
  
  const handleClose = async () => {
    await invoke("close_translation_popup");
  };
  
  return (
    <Card className="p-4 bg-background/95 backdrop-blur">
      {/* Header */}
      <div className="flex items-center justify-between mb-2">
        <span className="text-sm font-medium">Translation</span>
        <div className="flex gap-1">
          <Button size="icon" variant="ghost" onClick={handleCopy}>
            <Copy className="h-4 w-4" />
          </Button>
          <Button size="icon" variant="ghost" onClick={handlePin}>
            <Pin className={isPinned ? "h-4 w-4 fill-current" : "h-4 w-4"} />
          </Button>
          <Button size="icon" variant="ghost" onClick={handleClose}>
            <X className="h-4 w-4" />
          </Button>
        </div>
      </div>
      
      {/* Translation Text */}
      <div className="text-sm whitespace-pre-wrap max-h-40 overflow-y-auto">
        {translation || "Translating..."}
      </div>
    </Card>
  );
}

// Add to routing: popup.html → TranslationPopup component
```

#### **Testing Checklist**
```bash
✓ Manual Tests:
  1. Trigger translation → Popup shows
  2. Translation displays correctly
  3. Copy button copies to clipboard
  4. Pin button keeps window on top
  5. Close button closes popup
  6. Popup position saved (if remember_position enabled)
  7. Popup reappears at saved position
  8. Popup auto-closes after 10 seconds (optional)

✓ Visual Tests:
  - Popup looks clean
  - Buttons work
  - Text wraps correctly
  - Scrollbar appears for long text
  - Backdrop blur works

✓ Edge Cases:
  - Very long translation (10000 chars)
  - Multi-line text with newlines
  - Special characters (emoji, etc.)
```

#### **Deliverables**
- [ ] Translation popup implemented
- [ ] All buttons functional
- [ ] Position saving works
- [ ] UI polished
- [ ] All tests pass

---

### **Day 3.4: License Dialogs**

#### **Tasks**
```tsx
// src/components/License/TrialStatusDialog.tsx

import { Dialog, DialogContent, DialogHeader, DialogTitle } from "../ui/dialog";
import { Button } from "../ui/button";
import { Badge } from "../ui/badge";

interface TrialStatusDialogProps {
  open: boolean;
  onClose: () => void;
  daysRemaining: number;
  onActivate: () => void;
}

export function TrialStatusDialog({
  open,
  onClose,
  daysRemaining,
  onActivate
}: TrialStatusDialogProps) {
  return (
    <Dialog open={open} onOpenChange={onClose}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>Trial Version</DialogTitle>
        </DialogHeader>
        
        <div className="space-y-4">
          <div className="text-center">
            <Badge variant="warning" className="text-lg px-4 py-2">
              {daysRemaining} days remaining
            </Badge>
          </div>
          
          <p className="text-sm text-muted-foreground">
            You are using the trial version. Upgrade to Pro for unlimited access.
          </p>
          
          <div className="flex gap-2">
            <Button onClick={onActivate} className="flex-1">
              Activate Pro
            </Button>
            <Button onClick={onClose} variant="outline" className="flex-1">
              Continue Trial
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}

// src/components/License/ActivationDialog.tsx

import { Dialog, DialogContent, DialogHeader, DialogTitle } from "../ui/dialog";
import { Button } from "../ui/button";
import { Input } from "../ui/input";
import { Label } from "../ui/label";
import { useState } from "react";
import { invoke } from "@tauri-apps/api/core";

interface ActivationDialogProps {
  open: boolean;
  onClose: () => void;
  onSuccess: () => void;
}

export function ActivationDialog({
  open,
  onClose,
  onSuccess
}: ActivationDialogProps) {
  const [phone, setPhone] = useState("");
  const [key, setKey] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  
  const handleActivate = async () => {
    setLoading(true);
    setError("");
    
    try {
      await invoke("activate_pro", { phone, key });
      onSuccess();
      onClose();
    } catch (err) {
      setError(String(err));
    } finally {
      setLoading(false);
    }
  };
  
  return (
    <Dialog open={open} onOpenChange={onClose}>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>Activate Pro Version</DialogTitle>
        </DialogHeader>
        
        <div className="space-y-4">
          <div>
            <Label>Phone Number</Label>
            <Input
              type="tel"
              placeholder="0376838024"
              value={phone}
              onChange={(e) => setPhone(e.target.value)}
            />
          </div>
          
          <div>
            <Label>Activation Key</Label>
            <Input
              type="text"
              placeholder="XXXX-XXXX-XXXX-XXXX"
              value={key}
              onChange={(e) => setKey(e.target.value)}
            />
          </div>
          
          {error && (
            <p className="text-sm text-destructive">{error}</p>
          )}
          
          <div className="flex gap-2">
            <Button
              onClick={handleActivate}
              disabled={loading || !phone || !key}
              className="flex-1"
            >
              {loading ? "Activating..." : "Activate"}
            </Button>
            <Button onClick={onClose} variant="outline" className="flex-1">
              Cancel
            </Button>
          </div>
          
          <p className="text-xs text-muted-foreground text-center">
            Need help? Contact: 0376838024 (Zalo)
          </p>
        </div>
      </DialogContent>
    </Dialog>
  );
}

// Similar for TrialExpiredDialog, ProInfoDialog
```

#### **Testing Checklist**
```bash
✓ Manual Tests:
  1. Launch app → Trial dialog shows (first time)
  2. Click "Activate Pro" → Activation dialog opens
  3. Enter valid phone + key → Activation succeeds
  4. Enter invalid key → Error message shows
  5. Trial expires → Trial expired dialog shows
  6. Click "Continue Trial" → Dialog closes, app usable

✓ Flow Tests:
  Trial Flow:
    1. First launch → Start trial (7 days)
    2. Day 3 → Trial status shows "4 days remaining"
    3. Day 7 → Trial expired dialog
    4. Can't use app until activated
    
  Activation Flow:
    1. Click "Activate Pro"
    2. Enter phone + key
    3. Success → Pro badge shows
    4. Restart app → Still Pro (persists)

✓ UI Tests:
  - Dialogs look polished
  - Buttons work
  - Input validation works
  - Error messages clear
```

#### **Deliverables**
- [ ] All license dialogs implemented
- [ ] Activation flow works
- [ ] Trial flow works
- [ ] UI polished
- [ ] All tests pass

---

### **Day 3.5: UI Polish & Testing**

#### **Tasks**
```bash
□ Polish all UI components
  - Consistent spacing
  - Smooth animations
  - Error states
  - Loading states
  - Empty states

□ Add dark mode (optional)
  - Copy VoiceTypr dark mode setup
  - Test both themes

□ Add system tray icon
  - Show/hide main window
  - Quick settings
  - Quit app

□ Accessibility improvements
  - Keyboard navigation
  - Screen reader support
  - Focus indicators

□ Performance optimization
  - Lazy load components
  - Memoize expensive calculations
  - Optimize re-renders
```

#### **Testing Checklist**
```bash
✓ Visual Regression Tests:
  - Take screenshots of all screens
  - Compare with design mockups
  - Fix any inconsistencies

✓ Interaction Tests:
  - Click all buttons
  - Fill all forms
  - Trigger all dialogs
  - Test keyboard shortcuts
  - Test drag (popup window)

✓ Cross-browser Tests:
  - Works in dev mode
  - Works in production build
  - No console errors

✓ Accessibility Tests:
  - Tab through all controls
  - Use screen reader
  - Check color contrast
```

#### **Deliverables**
- [ ] UI fully polished
- [ ] Dark mode works (if implemented)
- [ ] System tray functional
- [ ] Accessibility improved
- [ ] All visual tests pass

---

### **Phase 3 Exit Criteria**
```
✓ Main settings window complete and polished
✓ Translation popup works perfectly
✓ All license dialogs functional
✓ System tray integrated
✓ Dark mode works (optional)
✓ Accessibility standards met
✓ All UI tests pass
✓ No visual bugs
✓ Ready for Phase 4 (Final Testing)
```

---

## ✅ PHASE 4: TESTING & LAUNCH (3-4 ngày)

### **Mục tiêu**
- Comprehensive testing
- Bug fixes
- Performance tuning
- Build production version
- Prepare for release

---

### **Day 4.1: End-to-End Testing**

#### **Test Scenarios**
```bash
Scenario 1: First Time User
  1. Download and install app
  2. First launch → Trial starts automatically
  3. See onboarding/tutorial (optional)
  4. Configure hotkey
  5. Select languages
  6. Test translation
  ✓ Expected: Smooth first-time experience

Scenario 2: Daily Usage
  1. Select text in any app
  2. Press hotkey
  3. Translation popup appears
  4. Copy translation
  5. Close popup
  6. Repeat 50 times
  ✓ Expected: Fast and reliable

Scenario 3: Settings Changes
  1. Open settings
  2. Change language pair
  3. Change hotkey
  4. Toggle auto-paste
  5. Test translation with new settings
  ✓ Expected: Changes apply immediately

Scenario 4: Trial to Pro
  1. Use app during trial
  2. Trial expires
  3. Activate Pro with valid key
  4. Continue using app
  ✓ Expected: Seamless upgrade

Scenario 5: Error Handling
  1. Disconnect internet
  2. Try translation → Show error
  3. Reconnect internet
  4. Retry → Works
  ✓ Expected: Graceful error handling

Scenario 6: Edge Cases
  1. Translate empty text → Handle gracefully
  2. Translate 10,000 words → Chunking works
  3. Press hotkey 100 times rapidly → No crashes
  4. Change hotkey while translating → No conflicts
  ✓ Expected: No crashes or bugs
```

#### **Testing Checklist**
```bash
✓ Functional Tests:
  - All features work
  - No broken buttons
  - No missing functionality

✓ Integration Tests:
  - Services work together
  - Data flows correctly
  - Events trigger properly

✓ Performance Tests:
  - Startup < 1 second
  - Translation < 1 second (avg)
  - Memory < 50MB RAM
  - No memory leaks

✓ Stress Tests:
  - 1000 translations → No degradation
  - Leave app open 24 hours → No issues
  - Rapid hotkey presses → No crashes
```

#### **Bug Tracking**
```bash
Create bug list:
  Priority 1 (Critical - Must fix):
    - App crashes
    - Data loss
    - Security issues
    
  Priority 2 (High - Should fix):
    - Major features broken
    - Poor performance
    - Confusing UX
    
  Priority 3 (Medium - Nice to fix):
    - Minor bugs
    - Visual glitches
    - Edge cases
    
  Priority 4 (Low - Future):
    - Feature requests
    - Optimizations
    - Polish
```

#### **Deliverables**
- [ ] All test scenarios executed
- [ ] Bug list created and prioritized
- [ ] P1 bugs fixed
- [ ] P2 bugs fixed (or documented)
- [ ] Test report written

---

### **Day 4.2: Bug Fixes & Optimization**

#### **Tasks**
```bash
□ Fix P1 bugs (critical)
  - Debug crashes
  - Fix data corruption
  - Patch security issues

□ Fix P2 bugs (high priority)
  - Fix broken features
  - Improve performance
  - Enhance UX

□ Performance optimization
  - Profile app with Rust profiler
  - Identify bottlenecks
  - Optimize slow functions
  - Reduce memory usage

□ Code cleanup
  - Remove dead code
  - Add comments
  - Format code
  - Run linters
```

#### **Performance Tuning**
```bash
✓ Backend (Rust):
  cargo build --release
  cargo clippy -- -D warnings
  cargo fmt --check
  
  Profile with:
  cargo install flamegraph
  cargo flamegraph --bin autotrans-tauri
  
  Optimize:
  - Use Rc/Arc for shared data
  - Avoid unnecessary clones
  - Use lazy_static for constants
  - Cache expensive computations

✓ Frontend (React):
  pnpm build
  
  Optimize:
  - Memoize components (React.memo)
  - Use useCallback for functions
  - Use useMemo for calculations
  - Lazy load heavy components
  - Code splitting for routes
```

#### **Deliverables**
- [ ] All P1 bugs fixed
- [ ] All P2 bugs fixed (90%+)
- [ ] Performance optimized
- [ ] Code cleaned up
- [ ] All tests pass

---

### **Day 4.3: Build & Packaging**

#### **Tasks**
```bash
□ Configure production build
  Edit: src-tauri/tauri.conf.json
    - Set version: "0.1.0"
    - Set bundle identifier: "com.autotrans.app"
    - Configure installer
    - Set icon

□ Build production version
  pnpm tauri build --release
  
  Outputs:
  - Windows: 
    - NSIS installer: autotrans_0.1.0_x64-setup.exe
    - MSI installer: autotrans_0.1.0_x64_en-US.msi
    - Portable: autotrans.exe
  
  - macOS (optional):
    - DMG: AutoTrans_0.1.0_x64.dmg
    - App bundle: AutoTrans.app
  
  - Linux (optional):
    - AppImage: autotrans_0.1.0_amd64.AppImage
    - deb: autotrans_0.1.0_amd64.deb

□ Test installers
  1. Install on clean Windows machine
  2. Verify app works
  3. Uninstall cleanly
  4. No leftover files

□ Code signing (optional)
  - Windows: Sign .exe with certificate
  - macOS: Sign .app with Apple certificate
```

#### **Testing Checklist**
```bash
✓ Build Tests:
  - Release build succeeds
  - No build warnings
  - Binary size reasonable (~15MB)
  - Startup time < 1 second

✓ Installer Tests:
  - Installer runs without errors
  - App installs to correct location
  - Desktop shortcut created
  - Start menu entry created
  - Uninstaller works
  - No leftover files after uninstall

✓ Production Tests:
  - Run on clean machine
  - All features work
  - No development artifacts
  - No console logs
```

#### **Deliverables**
- [ ] Production build successful
- [ ] Installers created and tested
- [ ] Binary size acceptable
- [ ] Code signed (if applicable)
- [ ] Ready for distribution

---

### **Day 4.4: Documentation & Launch Prep**

#### **Tasks**
```bash
□ Write user documentation
  - Installation guide
  - Quick start guide
  - Feature overview
  - FAQ
  - Troubleshooting

□ Write developer documentation
  - Architecture overview
  - Build instructions
  - Contributing guide
  - Code structure

□ Prepare release notes
  Changelog v0.1.0:
    New Features:
    - Instant translation with global hotkey
    - Support for 50+ languages
    - Auto-paste translated text
    - Customizable hotkeys
    - Trial & Pro license system
    
    Technical:
    - Built with Tauri + React
    - 50% less RAM than old version
    - 70% smaller binary size
    - 3x faster startup

□ Create release assets
  - README.md
  - CHANGELOG.md
  - LICENSE.md
  - Screenshots
  - Demo video (optional)

□ Setup auto-updater (optional)
  - Configure tauri-plugin-updater
  - Host update JSON
  - Test update flow
```

#### **Launch Checklist**
```bash
✓ Pre-launch:
  - All tests pass ✓
  - All P1/P2 bugs fixed ✓
  - Documentation complete ✓
  - Installers ready ✓
  - Release notes written ✓

✓ Launch:
  - Upload installers to GitHub Releases
  - Publish release notes
  - Announce on social media (optional)
  - Notify users (optional)

✓ Post-launch:
  - Monitor for bug reports
  - Gather user feedback
  - Plan next iteration
```

#### **Deliverables**
- [ ] User documentation complete
- [ ] Developer documentation complete
- [ ] Release notes published
- [ ] All assets ready
- [ ] App launched!

---

### **Phase 4 Exit Criteria**
```
✓ All critical bugs fixed
✓ Performance optimized
✓ Production build successful
✓ Installers tested
✓ Documentation complete
✓ Release published
✓ App ready for users!
```

---

## 🚨 RISK MANAGEMENT

### **Technical Risks**

#### **Risk 1: Rust Learning Curve**
- **Probability**: High
- **Impact**: Medium
- **Mitigation**:
  - Allocate extra time in Phase 0 for learning
  - Study VoiceTypr code extensively
  - Start with simple features
  - Use Rust community resources
  - Pair with experienced Rust developer (optional)

#### **Risk 2: Tauri Plugin Issues**
- **Probability**: Medium
- **Impact**: High
- **Mitigation**:
  - Test plugins early in Phase 1
  - Have fallback plan (direct OS APIs)
  - Check plugin compatibility
  - Report issues to Tauri team

#### **Risk 3: Google Translate API Changes**
- **Probability**: Low
- **Impact**: High
- **Mitigation**:
  - Use unofficial API (may break)
  - Monitor for API changes
  - Have backup translation service
  - Consider official Google Cloud Translation API

#### **Risk 4: Performance Issues**
- **Probability**: Medium
- **Impact**: Medium
- **Mitigation**:
  - Profile early and often
  - Set performance benchmarks
  - Optimize critical paths
  - Use async/await properly

#### **Risk 5: Cross-platform Bugs**
- **Probability**: High (if doing macOS/Linux)
- **Impact**: Medium
- **Mitigation**:
  - Test on all target platforms
  - Use platform-specific code carefully
  - Leverage Tauri abstractions
  - Start with Windows only

---

### **Timeline Risks**

#### **Risk: Project Takes Longer Than 4 Weeks**
- **Probability**: Medium
- **Impact**: Low
- **Mitigation**:
  - Build buffer into timeline
  - Prioritize P0/P1 features
  - Cut P2/P3 features if needed
  - Extend timeline if necessary

#### **Risk: Scope Creep**
- **Probability**: High
- **Impact**: Medium
- **Mitigation**:
  - Stick to defined scope
  - Document feature requests for v2
  - Focus on core functionality
  - Say no to nice-to-haves

---

## 🔄 ROLLBACK PLAN

### **If Migration Fails**

#### **Option 1: Continue with WPF**
```
1. Pause Tauri development
2. Continue developing WPF version
3. Apply lessons learned
4. Revisit migration later
```

#### **Option 2: Hybrid Approach**
```
1. Keep WPF for complex features
2. Use Tauri for new features
3. Gradually migrate
4. Maintain both codebases temporarily
```

#### **Option 3: Restart with Different Stack**
```
1. Evaluate other frameworks:
   - Electron (easier but heavier)
   - Flutter (good for UI)
   - Native C++ with Qt
2. Choose based on requirements
3. Apply migration learnings
```

---

## 📊 SUCCESS METRICS

### **Technical Metrics**
```
✓ RAM usage: < 50MB (vs 81MB) = 38% reduction
✓ Binary size: < 20MB (vs 50MB) = 60% reduction
✓ Startup time: < 1s (vs 2-3s) = 66% faster
✓ Translation speed: < 1s average
✓ Hotkey response: < 50ms
✓ Zero crashes in testing
```

### **Quality Metrics**
```
✓ Code coverage: > 70%
✓ All P1 bugs fixed: 100%
✓ All P2 bugs fixed: > 90%
✓ Documentation complete: 100%
✓ User acceptance: Positive feedback
```

### **Business Metrics**
```
✓ Development time: ≤ 4 weeks
✓ Feature parity: 100% (vs old version)
✓ User satisfaction: > 80%
✓ Adoption rate: > old version
```

---

## 📝 DAILY REPORTING

### **Daily Standup Format**
```
Yesterday:
- Completed: [tasks]
- Challenges: [issues]
- Solutions: [fixes]

Today:
- Plan: [tasks]
- Focus: [priority]
- Blockers: [if any]

Metrics:
- Progress: X% of phase
- Tests: X passing, Y failing
- Bugs: X fixed, Y remaining
```

---

## 🎯 FINAL NOTES

### **Key Success Factors**
1. ✅ **Follow VoiceTypr patterns** - Don't reinvent the wheel
2. ✅ **Test continuously** - Don't wait until the end
3. ✅ **Commit frequently** - Small, incremental changes
4. ✅ **Document as you go** - Don't leave it for later
5. ✅ **Ask for help** - Rust/Tauri community is helpful
6. ✅ **Stay focused** - Stick to the plan, avoid scope creep

### **Remember**
- **Migration is feasible** - VoiceTypr proves it works
- **Take your time in Phase 0** - Learning is investment
- **Test early, test often** - Catch bugs early
- **Performance matters** - Profile and optimize
- **UI/UX is important** - Polish makes the difference
- **Documentation saves time** - Future you will thank you

---

**Good luck with the migration! 🚀**

**Questions? Review this plan, study VoiceTypr code, and start coding!**
