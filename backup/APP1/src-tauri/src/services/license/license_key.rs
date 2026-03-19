use sha2::{Sha256, Digest};

const SECRET_SALT: &str = "AutoTrans_License_Secret_2024";

/// License key service - Generate and verify keys
pub struct LicenseKeyService;

impl LicenseKeyService {
    /// Generate license key from email and hardware ID
    /// Key format: KEY-XXXX-XXXX-XXXX-XXXX (20 chars after KEY-)
    /// Key KHÔNG HẾT HẠN - dùng được mãi
    pub fn generate_key(email: &str, hardware_id: &str) -> String {
        let email_lower = email.to_lowercase().trim().to_string();
        
        // Create unique string for hashing
        let input = format!("{}|{}|{}", email_lower, hardware_id, SECRET_SALT);
        
        // SHA256 hash
        let mut hasher = Sha256::new();
        hasher.update(input.as_bytes());
        let result = hasher.finalize();
        
        // Convert to hex string
        let hex = format!("{:x}", result);
        
        // Take first 20 characters and format as KEY-XXXX-XXXX-XXXX-XXXX
        let key_part = &hex[..20].to_uppercase();
        format!(
            "KEY-{}-{}-{}-{}",
            &key_part[0..4],
            &key_part[4..8],
            &key_part[8..12],
            &key_part[12..16]
        )
    }
    
    /// Verify license key
    /// Returns true if key matches email + hardware_id
    pub fn verify_key(email: &str, key: &str, hardware_id: &str) -> bool {
        let expected_key = Self::generate_key(email, hardware_id);
        
        // Case-insensitive comparison
        expected_key.to_uppercase() == key.trim().to_uppercase()
    }
    
    /// Validate key format
    /// Format: KEY-XXXX-XXXX-XXXX-XXXX (where X is 0-9 or A-F)
    pub fn is_valid_key_format(key: &str) -> bool {
        let key = key.trim().to_uppercase();
        
        // Check length
        if key.len() != 23 {
            return false;
        }
        
        // Check prefix
        if !key.starts_with("KEY-") {
            return false;
        }
        
        // Check format: KEY-XXXX-XXXX-XXXX-XXXX
        let parts: Vec<&str> = key.split('-').collect();
        if parts.len() != 5 {
            return false;
        }
        
        if parts[0] != "KEY" {
            return false;
        }
        
        // Check each part is 4 hex chars
        for i in 1..5 {
            if parts[i].len() != 4 {
                return false;
            }
            if !parts[i].chars().all(|c| c.is_ascii_hexdigit()) {
                return false;
            }
        }
        
        true
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    
    #[test]
    fn test_generate_key() {
        let email = "test@gmail.com";
        let hardware_id = "HW123";
        
        let key = LicenseKeyService::generate_key(email, hardware_id);
        
        assert!(key.starts_with("KEY-"));
        assert_eq!(key.len(), 23);
    }
    
    #[test]
    fn test_verify_key() {
        let email = "test@gmail.com";
        let hardware_id = "HW123";
        
        let key = LicenseKeyService::generate_key(email, hardware_id);
        
        // Should verify successfully
        assert!(LicenseKeyService::verify_key(email, &key, hardware_id));
        
        // Should fail with wrong email
        assert!(!LicenseKeyService::verify_key("wrong@gmail.com", &key, hardware_id));
        
        // Should fail with wrong hardware_id
        assert!(!LicenseKeyService::verify_key(email, &key, "WRONG_HW"));
    }
    
    #[test]
    fn test_key_format_validation() {
        assert!(LicenseKeyService::is_valid_key_format("KEY-1234-5678-9ABC-DEF0"));
        assert!(LicenseKeyService::is_valid_key_format("key-1234-5678-9abc-def0")); // Case insensitive
        
        assert!(!LicenseKeyService::is_valid_key_format("KEY-123-5678-9ABC-DEF0")); // Wrong length
        assert!(!LicenseKeyService::is_valid_key_format("XXX-1234-5678-9ABC-DEF0")); // Wrong prefix
        assert!(!LicenseKeyService::is_valid_key_format("KEY-123G-5678-9ABC-DEF0")); // Invalid char
    }
    
    #[test]
    fn test_key_consistency() {
        let email = "user@gmail.com";
        let hardware_id = "HW_TEST_123";
        
        // Generate key twice - should be same
        let key1 = LicenseKeyService::generate_key(email, hardware_id);
        let key2 = LicenseKeyService::generate_key(email, hardware_id);
        
        assert_eq!(key1, key2);
    }
    
    #[test]
    fn test_email_case_insensitive() {
        let hardware_id = "HW123";
        
        let key1 = LicenseKeyService::generate_key("Test@Gmail.Com", hardware_id);
        let key2 = LicenseKeyService::generate_key("test@gmail.com", hardware_id);
        
        assert_eq!(key1, key2);
        
        // Verify should work with different case
        assert!(LicenseKeyService::verify_key("TEST@GMAIL.COM", &key1, hardware_id));
    }
}
