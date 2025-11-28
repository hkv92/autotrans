import { create } from "zustand";
import { invoke } from "@tauri-apps/api/core";
import type { Settings } from "../types/settings";
import { logger } from "@/lib/logger";
import { TIMING } from "@/lib/constants";

interface SettingsStore {
  settings: Settings | null;
  loading: boolean;
  error: string | null;
  
  // Actions
  loadSettings: () => Promise<void>;
  updateSettings: (updates: Partial<Settings>) => Promise<void>;
  resetSettings: () => Promise<void>;
}

// Debounce timer for auto-save
let saveTimer: ReturnType<typeof setTimeout> | null = null;

export const useSettings = create<SettingsStore>((set, get) => ({
  settings: null,
  loading: false,
  error: null,

  loadSettings: async () => {
    set({ loading: true, error: null });
    try {
      const settings = await invoke<Settings>("get_settings");
      set({ settings, loading: false });
      logger.debug("Settings loaded", settings);
    } catch (error) {
      logger.error("Failed to load settings", error);
      set({ error: String(error), loading: false });
    }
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
      try {
        logger.debug("Auto-saving settings to backend");
        await invoke("save_settings", { settings: newSettings });
        logger.info("Settings saved successfully");
      } catch (error) {
        logger.error("Failed to save settings", error);
        set({ error: String(error) });
      }
    }, TIMING.SETTINGS_SAVE_DEBOUNCE);
    
    logger.debug(`Save timer started (${TIMING.SETTINGS_SAVE_DEBOUNCE}ms)`);
  },

  resetSettings: async () => {
    set({ loading: true, error: null });
    try {
      const settings = await invoke<Settings>("reset_settings");
      set({ settings, loading: false });
      logger.info("Settings reset to defaults");
    } catch (error) {
      logger.error("Failed to reset settings", error);
      set({ error: String(error), loading: false });
    }
  },
}));
