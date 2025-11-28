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

// Debounce timer for auto-save
let saveTimer: NodeJS.Timeout | null = null;

export const useSettings = create<SettingsStore>((set, get) => ({
  settings: null,
  loading: false,
  error: null,

  loadSettings: async () => {
    set({ loading: true, error: null });
    try {
      const settings = await invoke<Settings>("get_settings");
      set({ settings, loading: false });
      console.log("[Settings] Loaded settings:", settings);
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
    
    // Update state immediately for UI responsiveness
    set({ settings: newSettings });
    console.log("[Settings] State updated (UI):", updates);
    
    // Debounce auto-save to backend (500ms)
    if (saveTimer) {
      clearTimeout(saveTimer);
      console.log("[Settings] Cleared previous save timer");
    }
    
    saveTimer = setTimeout(async () => {
      try {
        console.log("[Settings] Auto-saving to backend...", newSettings);
        await invoke("save_settings", { settings: newSettings });
        console.log("[Settings] ✅ Auto-save complete");
      } catch (error) {
        console.error("[Settings] ❌ Auto-save failed:", error);
        set({ error: String(error) });
      }
    }, 500);
    
    console.log("[Settings] Save timer started (500ms)");
  },

  resetSettings: async () => {
    set({ loading: true, error: null });
    try {
      const settings = await invoke<Settings>("reset_settings");
      set({ settings, loading: false });
      console.log("[Settings] Settings reset to defaults");
    } catch (error) {
      console.error("Failed to reset settings:", error);
      set({ error: String(error), loading: false });
    }
  },
}));
