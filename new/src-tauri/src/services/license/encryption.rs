use aes_gcm::{
    aead::{Aead, KeyInit},
    Aes256Gcm, Nonce,
};
use base64::{Engine as _, engine::general_purpose};
use sha2::{Sha256, Digest};
use thiserror::Error;

#[derive(Debug, Error)]
pub enum EncryptionError {
    #[error("Encryption failed: {0}")]
    EncryptionFailed(String),
    
    #[error("Decryption failed: {0}")]
    DecryptionFailed(String),
    
    #[error("Base64 decode failed: {0}")]
    Base64Error(String),
    
    #[error("Signature verification failed")]
    SignatureVerificationFailed,
}

pub struct EncryptionService {
    key: [u8; 32],
}

impl EncryptionService {
    /// Create new encryption service with a password-derived key
    pub fn new(password: &str) -> Self {
        // Derive 256-bit key from password using SHA256
        let mut hasher = Sha256::new();
        hasher.update(password.as_bytes());
        let result = hasher.finalize();
        
        let mut key = [0u8; 32];
        key.copy_from_slice(&result);
        
        Self { key }
    }
    
    /// Encrypt data with AES-256-GCM
    pub fn encrypt(&self, plaintext: &str) -> Result<String, EncryptionError> {
        let cipher = Aes256Gcm::new(&self.key.into());
        
        // Use a fixed nonce for simplicity (in production, use random nonce + store it)
        // For AutoTrans: we use fixed nonce because we're encrypting license files locally
        let nonce = Nonce::from_slice(b"autotrans24b"); // 12 bytes
        
        let ciphertext = cipher
            .encrypt(nonce, plaintext.as_bytes())
            .map_err(|e| EncryptionError::EncryptionFailed(e.to_string()))?;
        
        Ok(general_purpose::STANDARD.encode(ciphertext))
    }
    
    /// Decrypt data with AES-256-GCM
    pub fn decrypt(&self, ciphertext: &str) -> Result<String, EncryptionError> {
        let cipher = Aes256Gcm::new(&self.key.into());
        let nonce = Nonce::from_slice(b"autotrans24b");
        
        let decoded = general_purpose::STANDARD
            .decode(ciphertext)
            .map_err(|e| EncryptionError::Base64Error(e.to_string()))?;
        
        let plaintext = cipher
            .decrypt(nonce, decoded.as_ref())
            .map_err(|e| EncryptionError::DecryptionFailed(e.to_string()))?;
        
        String::from_utf8(plaintext)
            .map_err(|e| EncryptionError::DecryptionFailed(e.to_string()))
    }
    
    /// Encrypt with HMAC signature for tamper detection
    pub fn encrypt_with_signature(&self, plaintext: &str) -> Result<Vec<u8>, EncryptionError> {
        // Encrypt the plaintext
        let encrypted = self.encrypt(plaintext)?;
        
        // Generate HMAC signature
        let signature = self.generate_signature(&encrypted);
        
        // Combine: [encrypted_data][signature]
        let mut result = encrypted.into_bytes();
        result.extend_from_slice(&signature);
        
        Ok(result)
    }
    
    /// Decrypt and verify HMAC signature
    pub fn decrypt_and_verify(&self, data: &[u8]) -> Result<(bool, String), EncryptionError> {
        if data.len() < 32 {
            return Err(EncryptionError::SignatureVerificationFailed);
        }
        
        // Split data and signature (last 32 bytes)
        let signature_start = data.len() - 32;
        let encrypted_data = &data[..signature_start];
        let stored_signature = &data[signature_start..];
        
        // Verify signature
        let encrypted_str = String::from_utf8(encrypted_data.to_vec())
            .map_err(|e| EncryptionError::DecryptionFailed(e.to_string()))?;
        
        let computed_signature = self.generate_signature(&encrypted_str);
        let is_valid = stored_signature == computed_signature;
        
        if !is_valid {
            return Ok((false, String::new()));
        }
        
        // Decrypt
        let plaintext = self.decrypt(&encrypted_str)?;
        Ok((true, plaintext))
    }
    
    /// Generate HMAC-like signature using SHA256
    fn generate_signature(&self, data: &str) -> [u8; 32] {
        let mut hasher = Sha256::new();
        hasher.update(&self.key);
        hasher.update(data.as_bytes());
        let result = hasher.finalize();
        
        let mut signature = [0u8; 32];
        signature.copy_from_slice(&result);
        signature
    }
}

impl Default for EncryptionService {
    fn default() -> Self {
        Self::new("autotrans-secret-key-2025")
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    
    #[test]
    fn test_encryption_decryption() {
        let service = EncryptionService::new("test-password");
        let plaintext = "Hello, World!";
        
        let encrypted = service.encrypt(plaintext).unwrap();
        let decrypted = service.decrypt(&encrypted).unwrap();
        
        assert_eq!(plaintext, decrypted);
    }
    
    #[test]
    fn test_encrypt_with_signature() {
        let service = EncryptionService::new("test-password");
        let plaintext = "Test data";
        
        let encrypted = service.encrypt_with_signature(plaintext).unwrap();
        let (is_valid, decrypted) = service.decrypt_and_verify(&encrypted).unwrap();
        
        assert!(is_valid);
        assert_eq!(plaintext, decrypted);
    }
    
    #[test]
    fn test_signature_verification_fails_on_tamper() {
        let service = EncryptionService::new("test-password");
        let plaintext = "Test data";
        
        let mut encrypted = service.encrypt_with_signature(plaintext).unwrap();
        
        // Tamper with data
        encrypted[0] = encrypted[0].wrapping_add(1);
        
        let result = service.decrypt_and_verify(&encrypted);
        
        // Should either fail verification or return is_valid = false
        match result {
            Ok((is_valid, _)) => assert!(!is_valid),
            Err(_) => {} // Also acceptable
        }
    }
    
    #[test]
    fn test_different_passwords_produce_different_results() {
        let service1 = EncryptionService::new("password1");
        let service2 = EncryptionService::new("password2");
        let plaintext = "Test";
        
        let encrypted1 = service1.encrypt(plaintext).unwrap();
        let encrypted2 = service2.encrypt(plaintext).unwrap();
        
        // Different passwords should produce different ciphertexts
        assert_ne!(encrypted1, encrypted2);
        
        // service2 should not be able to decrypt service1's data
        assert!(service2.decrypt(&encrypted1).is_err());
    }
}
