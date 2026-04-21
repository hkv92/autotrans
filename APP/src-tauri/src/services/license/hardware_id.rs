use sha2::{Digest, Sha256};
use sysinfo::System;

pub struct HardwareIdService;

impl HardwareIdService {
    /// Generate deep hardware ID from multiple hardware components
    /// Format: HW-XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX (32 hex chars from SHA256)
    pub fn get_hardware_id() -> String {
        let mut sys = System::new_all();
        sys.refresh_all();

        let mut fingerprint = String::new();

        // 1. CPU - Brand and name from first CPU
        let cpu_brand = sys
            .cpus()
            .first()
            .map(|cpu| cpu.brand())
            .unwrap_or("unknown");
        let cpu_name = sys
            .cpus()
            .first()
            .map(|cpu| cpu.name())
            .unwrap_or("unknown");
        fingerprint.push_str(&format!("CPU:{}|{}", cpu_brand, cpu_name));

        // 2. System name and hostname
        let system_name = System::name().unwrap_or_else(|| "unknown".to_string());
        let hostname = System::host_name().unwrap_or_else(|| "unknown".to_string());
        fingerprint.push_str(&format!("|SYS:{}|{}", system_name, hostname));

        // 3. OS version
        let os_version = System::os_version().unwrap_or_else(|| "unknown".to_string());
        fingerprint.push_str(&format!("|OS:{}", os_version));

        // 4. Total memory
        let total_memory = sys.total_memory();
        fingerprint.push_str(&format!("|MEM:{}", total_memory));

        // 5. CPU count
        let cpu_count = sys.cpus().len();
        fingerprint.push_str(&format!("|CORES:{}", cpu_count));

        // Hash with SHA256
        let mut hasher = Sha256::new();
        hasher.update(fingerprint.as_bytes());
        let result = hasher.finalize();

        // Take first 16 bytes (32 hex chars)
        let hex = format!("{:x}", result);
        format!("HW-{}", &hex[..32])
    }

    /// Verify hardware ID matches current machine
    #[allow(dead_code)]
    pub fn verify_hardware_id(stored_id: &str) -> bool {
        let current_id = Self::get_hardware_id();
        current_id == stored_id
    }

    /// Get detailed hardware info for debugging
    pub fn get_hardware_info() -> HardwareInfo {
        let mut sys = System::new_all();
        sys.refresh_all();

        HardwareInfo {
            cpu_brand: sys
                .cpus()
                .first()
                .map(|cpu| cpu.brand().to_string())
                .unwrap_or_else(|| "unknown".to_string()),
            cpu_name: sys
                .cpus()
                .first()
                .map(|cpu| cpu.name().to_string())
                .unwrap_or_else(|| "unknown".to_string()),
            cpu_cores: sys.cpus().len(),
            total_memory_mb: (sys.total_memory() / 1024 / 1024) as u64,
            system_name: System::name().unwrap_or_else(|| "unknown".to_string()),
            hostname: System::host_name().unwrap_or_else(|| "unknown".to_string()),
            os_version: System::os_version().unwrap_or_else(|| "unknown".to_string()),
            hardware_id: Self::get_hardware_id(),
        }
    }
}

#[derive(Debug, Clone, serde::Serialize, serde::Deserialize)]
pub struct HardwareInfo {
    pub cpu_brand: String,
    pub cpu_name: String,
    pub cpu_cores: usize,
    pub total_memory_mb: u64,
    pub system_name: String,
    pub hostname: String,
    pub os_version: String,
    pub hardware_id: String,
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_hardware_id_generation() {
        let id = HardwareIdService::get_hardware_id();

        // Should start with HW-
        assert!(id.starts_with("HW-"));

        // Should be 35 characters (HW- + 32 hex chars)
        assert_eq!(id.len(), 35);

        // Should be consistent (same machine = same ID)
        let id2 = HardwareIdService::get_hardware_id();
        assert_eq!(id, id2);
    }

    #[test]
    fn test_hardware_id_verification() {
        let id = HardwareIdService::get_hardware_id();

        // Should verify correctly
        assert!(HardwareIdService::verify_hardware_id(&id));

        // Should fail for different ID
        assert!(!HardwareIdService::verify_hardware_id("HW-INVALID"));
    }

    #[test]
    fn test_hardware_info() {
        let info = HardwareIdService::get_hardware_info();

        // Should have non-empty values
        assert!(!info.cpu_brand.is_empty());
        assert!(info.cpu_cores > 0);
        assert!(info.total_memory_mb > 0);
        assert!(!info.hardware_id.is_empty());
    }
}
