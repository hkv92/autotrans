import { useState, useCallback } from "react";
import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";

// Hotkey event payload from backend (matches Rust HotkeyEvent with camelCase)
export interface HotkeyEvent {
  shortcut: string;
  isPressed: boolean;
}

export function useHotkey() {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [registered, setRegistered] = useState(false);

  // Register hotkey
  const registerHotkey = useCallback(async (shortcut: string): Promise<boolean> => {
    setLoading(true);
    setError(null);
    try {
      await invoke<void>("register_hotkey", { shortcut });
      setRegistered(true);
      return true;
    } catch (err) {
      setError(err as string);
      setRegistered(false);
      return false;
    } finally {
      setLoading(false);
    }
  }, []);

  // Unregister hotkey
  const unregisterHotkey = useCallback(async (): Promise<boolean> => {
    setLoading(true);
    setError(null);
    try {
      await invoke<void>("unregister_hotkey");
      setRegistered(false);
      return true;
    } catch (err) {
      setError(err as string);
      return false;
    } finally {
      setLoading(false);
    }
  }, []);

  // Get current hotkey
  const getCurrentHotkey = useCallback(async (): Promise<string | null> => {
    try {
      const hotkey = await invoke<string | null>("get_current_hotkey");
      return hotkey;
    } catch (err) {
      setError(err as string);
      return null;
    }
  }, []);

  // Check if registered
  const checkRegistered = useCallback(async (): Promise<boolean> => {
    try {
      const isRegistered = await invoke<boolean>("is_hotkey_registered");
      setRegistered(isRegistered);
      return isRegistered;
    } catch (err) {
      setError(err as string);
      return false;
    }
  }, []);

  // Listen for hotkey press events (now includes is_pressed flag)
  const listenForHotkey = useCallback((callback: (event: HotkeyEvent) => void) => {
    const unlistenPromise = listen<HotkeyEvent>("hotkey-pressed", (event) => {
      console.log("Hotkey event:", event.payload);
      callback(event.payload);
    });

    return unlistenPromise;
  }, []);

  return {
    loading,
    error,
    registered,
    registerHotkey,
    unregisterHotkey,
    getCurrentHotkey,
    checkRegistered,
    listenForHotkey,
  };
}
