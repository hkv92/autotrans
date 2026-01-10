export type LicenseState = "Trial" | "Pending" | "Pro";

export interface TrialInfo {
  state: LicenseState;
  start_time: string; // ISO 8601 datetime
  end_time: string; // ISO 8601 datetime
  remaining_seconds: number;
}

export interface ProInfo {
  email: string;
  key: string;
  activated_at: string; // ISO 8601 datetime
}

export interface HardwareInfo {
  cpu_brand: string;
  cpu_cores: number;
  total_memory: number;
  system_name: string;
  os_version: string;
  hostname: string;
}

export interface GoogleUserInfo {
  email: string;
  name: string | null;
  picture: string | null;
}
