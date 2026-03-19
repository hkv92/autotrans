import { useState, useCallback } from "react";
import { invoke } from "@tauri-apps/api/core";
import { TrialInfo, ProInfo, HardwareInfo, LicenseState } from "@/types/license";

export function useLicense() {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Start trial
  const startTrial = useCallback(async (): Promise<boolean> => {
    setLoading(true);
    setError(null);
    try {
      await invoke<void>("start_trial");
      return true;
    } catch (err) {
      setError(err as string);
      return false;
    } finally {
      setLoading(false);
    }
  }, []);

  // Get trial info
  const getTrialInfo = useCallback(async (): Promise<TrialInfo | null> => {
    setLoading(true);
    setError(null);
    try {
      const info = await invoke<TrialInfo>("get_trial_info");
      return info;
    } catch (err) {
      setError(err as string);
      return null;
    } finally {
      setLoading(false);
    }
  }, []);

  // Check if trial is active
  const checkTrialActive = useCallback(async (): Promise<boolean> => {
    try {
      const isActive = await invoke<boolean>("check_trial_active");
      return isActive;
    } catch (err) {
      setError(err as string);
      return false;
    }
  }, []);

  // Get license state
  const getLicenseState = useCallback(async (): Promise<LicenseState | null> => {
    try {
      const state = await invoke<LicenseState>("get_license_state");
      return state;
    } catch (err) {
      setError(err as string);
      return null;
    }
  }, []);

  // Activate Pro license
  const activatePro = useCallback(
    async (email: string, key: string): Promise<boolean> => {
      setLoading(true);
      setError(null);
      try {
        await invoke<void>("activate_pro", { email, key });
        return true;
      } catch (err) {
        setError(err as string);
        return false;
      } finally {
        setLoading(false);
      }
    },
    []
  );

  // Get Pro info
  const getProInfo = useCallback(async (): Promise<ProInfo | null> => {
    setLoading(true);
    setError(null);
    try {
      const info = await invoke<ProInfo>("get_pro_info");
      return info;
    } catch (err) {
      setError(err as string);
      return null;
    } finally {
      setLoading(false);
    }
  }, []);

  // Check Pro license
  const checkProLicense = useCallback(
    async (email: string, key: string): Promise<boolean> => {
      setLoading(true);
      setError(null);
      try {
        const isValid = await invoke<boolean>("check_pro_license", {
          email,
          key,
        });
        return isValid;
      } catch (err) {
        setError(err as string);
        return false;
      } finally {
        setLoading(false);
      }
    },
    []
  );

  // Delete license file
  const deleteLicense = useCallback(async (): Promise<boolean> => {
    setLoading(true);
    setError(null);
    try {
      await invoke<void>("delete_license_file");
      return true;
    } catch (err) {
      setError(err as string);
      return false;
    } finally {
      setLoading(false);
    }
  }, []);

  // Get hardware info
  const getHardwareInfo = useCallback(async (): Promise<HardwareInfo | null> => {
    try {
      const info = await invoke<HardwareInfo>("get_hardware_info");
      return info;
    } catch (err) {
      setError(err as string);
      return null;
    }
  }, []);

  // Get hardware ID
  const getHardwareId = useCallback(async (): Promise<string | null> => {
    try {
      const id = await invoke<string>("get_hardware_id");
      return id;
    } catch (err) {
      setError(err as string);
      return null;
    }
  }, []);

  return {
    loading,
    error,
    startTrial,
    getTrialInfo,
    checkTrialActive,
    getLicenseState,
    activatePro,
    getProInfo,
    checkProLicense,
    deleteLicense,
    getHardwareInfo,
    getHardwareId,
  };
}
