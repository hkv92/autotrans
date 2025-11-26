import { create } from "zustand";
import { invoke } from "@tauri-apps/api/core";
import type { Settings } from "../types/settings";

interface SettingsStore {
  settings: Settings | null;
  loading: boolean;
  error: string | null;
  
  // Actions
  loadSettings: () => Promise<void>;
  updateSettings: (updates: Partial<Settings>) => Promise<void>;
  resetSettings: () => Promise<void>;
}

export const useSettings = create<SettingsStore>((set, get) => ({
  settings: null,
  loading: false,
  error: null,

  loadSettings: async () => {
    set({ loading: true, error: null });
    try {
      const settings = await invoke<Settings>("get_settings");
      set({ settings, loading: false });
    } catch (error) {
      console.error("Failed to load settings:", error);
      set({ error: String(error), loading: false });
    }
  },

  updateSettings: async (updates: Partial<Settings>) => {
    const current = get().settings;
    if (!current) {
      throw new Error("Settings not loaded");
    }

    const newSettings = { ...current, ...updates };
    
    try {
      await invoke("save_settings", { settings: newSettings });
      set({ settings: newSettings });
    } catch (error) {
      console.error("Failed to save settings:", error);
      throw error;
    }
  },

  resetSettings: async () => {
    set({ loading: true, error: null });
    try {
      const settings = await invoke<Settings>("reset_settings");
      set({ settings, loading: false });
    } catch (error) {
      console.error("Failed to reset settings:", error);
      set({ error: String(error), loading: false });
    }
  },
}));
