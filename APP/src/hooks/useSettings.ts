import { create } from "zustand";
import type { Settings, ShortcutBinding, BindingResponse } from "../types/settings";
import { logger } from "@/lib/logger";
import { TIMING, DEFAULT_SETTINGS } from "@/lib/constants";
import { safeInvoke } from "@/lib/error-handler";
import { invoke } from "@tauri-apps/api/core";

interface SettingsStore {
  settings: Settings | null;
  loading: boolean;
  error: string | null;
  
  // Actions
  loadSettings: () => Promise<void>;
  updateSettings: (updates: Partial<Settings>) => Promise<void>;
  resetSettings: () => Promise<void>;
  
  // Binding actions
  getBindings: () => Promise<Record<string, ShortcutBinding>>;
  getDefaultBindings: () => Promise<Record<string, ShortcutBinding>>;
  changeBinding: (id: string, binding: string) => Promise<BindingResponse>;
  resetBinding: (id: string) => Promise<BindingResponse>;
  suspendBinding: (id: string) => Promise<void>;
  resumeBinding: (id: string) => Promise<void>;
}

// Debounce timer for auto-save
let saveTimer: ReturnType<typeof setTimeout> | null = null;

export const useSettings = create<SettingsStore>((set, get) => ({
  settings: null,
  loading: false,
  error: null,

  loadSettings: async () => {
    set({ loading: true, error: null });
    
    // Use safeInvoke with DEFAULT_SETTINGS fallback
    const settings = await safeInvoke<Settings>(
      "get_settings",
      undefined,
      DEFAULT_SETTINGS as Settings
    );
    
    set({ settings, loading: false });
    logger.debug("Settings loaded", settings);
  },

  updateSettings: async (updates: Partial<Settings>) => {
    const current = get().settings;
    if (!current) {
      throw new Error("Settings not loaded");
    }

    const newSettings = { ...current, ...updates };
    
    // Update state immediately for UI responsiveness
    set({ settings: newSettings });
    logger.debug("Settings state updated", updates);
    
    // Debounce auto-save to backend (500ms)
    if (saveTimer) {
      clearTimeout(saveTimer);
      logger.debug("Cleared previous save timer");
    }
    
    saveTimer = setTimeout(async () => {
      logger.debug("Auto-saving settings to backend");
      
      // Use safeInvoke - will log error but not throw
      const success = await safeInvoke<void>("save_settings", { settings: newSettings }, undefined)
        .then(() => true)
        .catch(() => false);
      
      if (success) {
        logger.info("Settings saved successfully");
      } else {
        logger.error("Failed to save settings, will retry on next change");
        set({ error: "Failed to save settings" });
      }
    }, TIMING.SETTINGS_SAVE_DEBOUNCE);
    
    logger.debug(`Save timer started (${TIMING.SETTINGS_SAVE_DEBOUNCE}ms)`);
  },

  resetSettings: async () => {
    set({ loading: true, error: null });
    
    // Use safeInvoke with DEFAULT_SETTINGS fallback
    const settings = await safeInvoke<Settings>(
      "reset_settings",
      undefined,
      DEFAULT_SETTINGS as Settings
    );
    
    set({ settings, loading: false });
    logger.info("Settings reset to defaults");
  },

  getBindings: async () => {
    try {
      const bindings = await invoke<Record<string, ShortcutBinding>>("get_bindings");
      return bindings;
    } catch (error) {
      logger.error("Failed to get bindings:", error);
      return {};
    }
  },

  getDefaultBindings: async () => {
    try {
      const bindings = await invoke<Record<string, ShortcutBinding>>("get_default_bindings");
      return bindings;
    } catch (error) {
      logger.error("Failed to get default bindings:", error);
      return {};
    }
  },

  changeBinding: async (id: string, binding: string) => {
    try {
      const response = await invoke<BindingResponse>("change_binding", { id, binding });
      
      // Reload settings to get updated bindings
      if (response.success) {
        await get().loadSettings();
      }
      
      return response;
    } catch (error) {
      logger.error("Failed to change binding:", error);
      return { success: false, binding: null, error: String(error) };
    }
  },

  resetBinding: async (id: string) => {
    try {
      const response = await invoke<BindingResponse>("reset_binding", { id });
      
      // Reload settings to get updated bindings
      if (response.success) {
        await get().loadSettings();
      }
      
      return response;
    } catch (error) {
      logger.error("Failed to reset binding:", error);
      return { success: false, binding: null, error: String(error) };
    }
  },

  suspendBinding: async (id: string) => {
    try {
      await invoke("suspend_binding", { id });
    } catch (error) {
      logger.error("Failed to suspend binding:", error);
    }
  },

  resumeBinding: async (id: string) => {
    try {
      await invoke("resume_binding", { id });
    } catch (error) {
      logger.error("Failed to resume binding:", error);
    }
  },
}));
