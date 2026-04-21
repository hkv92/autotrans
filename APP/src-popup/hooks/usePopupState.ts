/**
 * usePopupState - Manages popup window state
 */

import { useState, useEffect, useRef } from "react";
import { getCurrentWebviewWindow } from "@tauri-apps/api/webviewWindow";
import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";
import { logger } from "../../src/lib/logger";
import { DEFAULT_SETTINGS } from "../../src/lib/constants";
import type { Settings } from "../../src/types/settings";

export function usePopupState() {
  const [settings, setSettings] = useState<Settings>(DEFAULT_SETTINGS as Settings);
  // getCurrentWebviewWindow() returns a NEW instance on each call — pin to ref
  // so it does not cause effects to re-run and reset timers.
  const currentWindowRef = useRef(getCurrentWebviewWindow());
  
  // Load initial settings
  useEffect(() => {
    logger.debug("Loading initial popup settings");
    
    invoke<Settings>("get_settings")
      .then((loadedSettings) => {
        setSettings(loadedSettings);
        logger.debug("Popup settings loaded", loadedSettings);
      })
      .catch((error) => {
        logger.error("Failed to load settings, using defaults", error);
      });
  }, []);
  
  // Listen for settings changes (real-time sync)
  useEffect(() => {
    logger.debug("Setting up settings-changed listener");
    
    const unlistenPromise = listen<Settings>("settings-changed", (event) => {
      logger.group("Settings Changed", () => {
        logger.debug("New settings received", event.payload);
      });
      setSettings(event.payload);
    });
    
    return () => {
      unlistenPromise.then((unlisten) => unlisten());
    };
  }, []);
  
  // Update specific settings
  const updateSetting = async (updates: Partial<Settings>) => {
    const newSettings = { ...settings, ...updates };
    setSettings(newSettings);
    
    try {
      await invoke("save_settings", { settings: newSettings });
      logger.debug("Setting updated", updates);
    } catch (error) {
      logger.error("Failed to save setting", error);
    }
  };
  
  // Apply UI changes based on settings
  useEffect(() => {
    currentWindowRef.current.setAlwaysOnTop(settings.pinned || false);
  }, [settings.pinned]);
  
  return {
    settings,
    updateSetting,
    isLocked: settings.locked !== undefined ? settings.locked : true,
    isPinned: settings.pinned !== undefined ? settings.pinned : false,
    autoCloseSeconds: settings.autoCloseSeconds || 0,
  };
}
