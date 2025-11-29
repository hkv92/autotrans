/// Secure storage for sensitive data (API keys, tokens, passwords)
/// 
/// Uses AES-256-GCM encryption with PBKDF2 key derivation from device hash.
/// Data is stored in a separate "secure.dat" file.
/// 
/// Learned from voicetypr (6.4k stars) secure storage implementation.

use aes_gcm::{
    aead::{Aead, KeyInit},
    Aes256Gcm, Nonce,
};
use base64::{engine::general_purpose, Engine as _};
use once_cell::sync::OnceCell;
use pbkdf2::pbkdf2_hmac;
use rand::Rng;
use sha2::Sha256;
use tauri::{AppHandle, Runtime};
use tauri_plugin_store::StoreExt;

// Encryption key storage - OnceCell ensures thread-safe single initialization
static ENCRYPTION_KEY: OnceCell<[u8; 32]> = OnceCell::new();

/// Initialize the encryption key using the device hash with PBKDF2
pub fn initialize_encryption_key() -> Result<(), String> {
    ENCRYPTION_KEY
        .get_or_try_init(|| {
            // Get device-specific identifier
            let device_hash = get_device_hash()?;

            // Validate device hash has sufficient entropy
            if device_hash.len() < 32 {
                return Err(format!(
                    "Device hash has insufficient entropy: {} chars (expected >=32)",
                    device_hash.len()
                ));
            }

            // Use PBKDF2 to derive a proper encryption key from the device hash
            let mut key = [0u8; 32];

            // Salt: app-specific constant + version for future migration support
            let salt = b"autotrans-secure-store-v1";

            // 100,000 iterations for good security/performance balance
            pbkdf2_hmac::<Sha256>(device_hash.as_bytes(), salt, 100_000, &mut key);

            // Verify key was properly generated (not all zeros)
            if key.iter().all(|&b| b == 0) {
                return Err("Failed to generate encryption key".to_string());
            }

            log::info!("Initialized encryption with PBKDF2-derived device-specific key");
            Ok(key)
        })
        .map(|_| ())
}

/// Get a device-specific hash for encryption key derivation
fn get_device_hash() -> Result<String, String> {
    use hostname::get;
    use sha2::{Digest, Sha256};
    use sysinfo::{System};

    let mut hasher = Sha256::new();

    // Combine multiple device-specific identifiers
    // Hostname
    if let Ok(hostname) = get() {
        if let Some(hostname_str) = hostname.to_str() {
            hasher.update(hostname_str.as_bytes());
        }
    }

    // CPU info
    let mut sys = System::new();
    sys.refresh_cpu_all();
    if let Some(cpu) = sys.cpus().first() {
        hasher.update(cpu.brand().as_bytes());
    }

    // OS info
    hasher.update(System::name().unwrap_or_default().as_bytes());
    hasher.update(System::os_version().unwrap_or_default().as_bytes());

    // Application-specific salt
    hasher.update(b"autotrans-device-id-v1");

    let result = hasher.finalize();
    let hash = format!("{:x}", result);

    if hash.len() < 32 {
        return Err("Device hash generation failed".to_string());
    }

    Ok(hash)
}

/// Encrypt a string value
fn encrypt_value(value: &str) -> Result<String, String> {
    let key = ENCRYPTION_KEY
        .get()
        .ok_or("Encryption key not initialized")?;

    let cipher = Aes256Gcm::new_from_slice(key).map_err(|_| "Failed to create cipher")?;

    // Generate random nonce
    let mut nonce_bytes = [0u8; 12];
    rand::thread_rng().fill(&mut nonce_bytes);
    let nonce = Nonce::from_slice(&nonce_bytes);

    // Encrypt
    let ciphertext = cipher
        .encrypt(nonce, value.as_bytes())
        .map_err(|_| "Encryption failed")?;

    // Combine nonce and ciphertext
    let mut combined = nonce_bytes.to_vec();
    combined.extend_from_slice(&ciphertext);

    // Base64 encode
    Ok(general_purpose::STANDARD.encode(combined))
}

/// Decrypt a string value
fn decrypt_value(encrypted: &str) -> Result<String, String> {
    let key = ENCRYPTION_KEY
        .get()
        .ok_or("Encryption key not initialized")?;

    // Base64 decode
    let combined = general_purpose::STANDARD
        .decode(encrypted)
        .map_err(|_| "Failed to decode encrypted value")?;

    if combined.len() < 12 {
        return Err("Invalid encrypted value".to_string());
    }

    // Split nonce and ciphertext
    let (nonce_bytes, ciphertext) = combined.split_at(12);
    let nonce = Nonce::from_slice(nonce_bytes);

    let cipher = Aes256Gcm::new_from_slice(key).map_err(|_| "Failed to create cipher")?;

    // Decrypt
    let plaintext = cipher
        .decrypt(nonce, ciphertext)
        .map_err(|_| "Decryption failed")?;

    String::from_utf8(plaintext).map_err(|_| "Invalid UTF-8 in decrypted value".to_string())
}

/// Set an encrypted value in the secure store
pub fn secure_set<R: Runtime>(app: &AppHandle<R>, key: &str, value: &str) -> Result<(), String> {
    let encrypted = encrypt_value(value)?;

    let store = app
        .store("secure.dat")
        .map_err(|e| format!("Failed to access secure store: {}", e))?;

    store.set(key, encrypted);
    store
        .save()
        .map_err(|e| format!("Failed to save secure store: {}", e))?;

    log::info!("Secure data saved for key: {}", key);
    Ok(())
}

/// Get and decrypt a value from the secure store with corruption recovery
pub fn secure_get<R: Runtime>(app: &AppHandle<R>, key: &str) -> Result<Option<String>, String> {
    // Try to access the store with recovery on failure
    let store = match app.store("secure.dat") {
        Ok(store) => store,
        Err(e) => {
            log::warn!("Secure store access failed: {}. This is normal on first run.", e);
            // Store doesn't exist or is inaccessible - this is OK, return None
            return Ok(None);
        }
    };

    match store.get(key) {
        Some(value) => {
            if let Some(encrypted) = value.as_str() {
                // Try to decrypt, but handle corruption gracefully
                match decrypt_value(encrypted) {
                    Ok(decrypted) => {
                        log::debug!("Secure data retrieved for key: {}", key);
                        Ok(Some(decrypted))
                    }
                    Err(e) => {
                        log::error!(
                            "Decryption failed for key '{}': {}. Data may be corrupted.",
                            key,
                            e
                        );

                        // Delete just this corrupted entry, not the whole store
                        store.delete(key);
                        if let Err(save_err) = store.save() {
                            log::error!(
                                "Failed to save store after removing corrupted key: {}",
                                save_err
                            );
                        }

                        // Return None - treat as missing data
                        Ok(None)
                    }
                }
            } else {
                log::error!(
                    "Invalid value type in secure store for key '{}' - expected string",
                    key
                );
                // Remove the corrupted entry
                store.delete(key);
                let _ = store.save();
                Ok(None)
            }
        }
        None => Ok(None),
    }
}

/// Delete a value from the secure store
pub fn secure_delete<R: Runtime>(app: &AppHandle<R>, key: &str) -> Result<(), String> {
    let store = app
        .store("secure.dat")
        .map_err(|e| format!("Failed to access secure store: {}", e))?;

    store.delete(key);
    store
        .save()
        .map_err(|e| format!("Failed to save secure store: {}", e))?;

    log::info!("Secure data deleted for key: {}", key);
    Ok(())
}

/// Check if a key exists in the secure store
pub fn secure_has<R: Runtime>(app: &AppHandle<R>, key: &str) -> Result<bool, String> {
    let store = match app.store("secure.dat") {
        Ok(store) => store,
        Err(_) => {
            // Store doesn't exist - key definitely doesn't exist
            return Ok(false);
        }
    };

    // Check if key exists AND is valid (can be decrypted)
    Ok(match store.get(key) {
        Some(value) => {
            if let Some(encrypted) = value.as_str() {
                // Only return true if we can successfully decrypt it
                decrypt_value(encrypted).is_ok()
            } else {
                false
            }
        }
        None => false,
    })
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_encryption_decryption() {
        initialize_encryption_key().unwrap();

        let original = "my-secret-api-key";
        let encrypted = encrypt_value(original).unwrap();
        let decrypted = decrypt_value(&encrypted).unwrap();

        assert_eq!(original, decrypted);
        assert_ne!(original, encrypted);
    }

    #[test]
    fn test_different_encryptions() {
        initialize_encryption_key().unwrap();

        let original = "test-value";
        let encrypted1 = encrypt_value(original).unwrap();
        let encrypted2 = encrypt_value(original).unwrap();

        // Different nonces should produce different ciphertexts
        assert_ne!(encrypted1, encrypted2);

        // But both should decrypt to the same value
        assert_eq!(decrypt_value(&encrypted1).unwrap(), original);
        assert_eq!(decrypt_value(&encrypted2).unwrap(), original);
    }

    #[test]
    fn test_decrypt_with_corrupted_data() {
        initialize_encryption_key().unwrap();

        // Test with invalid base64
        let result = decrypt_value("not-valid-base64!");
        assert!(result.is_err());
        assert!(result.unwrap_err().contains("Failed to decode"));

        // Test with valid base64 but corrupted data
        let result = decrypt_value("dGVzdA=="); // Just "test" in base64
        assert!(result.is_err());
    }
}
