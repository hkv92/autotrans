import { useState, useCallback, useEffect } from "react";
import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";

/**
 * Win32 Hotkey Hook (Windows-only)
 * 
 * Supports advanced features:
 * - Single keys (F5, Space, A)
 * - Combinations (Ctrl+T, Shift+F5)
 * - Double-press (Double Space, Double F5)
 * - Special keys (Phím 173-183 media keys)
 */
export function useWin32Hotkey() {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [started, setStarted] = useState(false);

  // Check if running on Windows
  const isWindows = typeof window !== 'undefined' && 
    (navigator.platform.toLowerCase().includes('win'));

  // Start Win32 hotkey manager (install hook)
  const startWin32Hotkeys = useCallback(async (): Promise<boolean> => {
    if (!isWindows) {
      setError("Win32 hotkeys only available on Windows");
      return false;
    }

    setLoading(true);
    setError(null);
    try {
      await invoke<void>("start_win32_hotkeys");
      setStarted(true);
      console.log("✅ Win32 hotkey manager started");
      return true;
    } catch (err) {
      const errMsg = String(err);
      setError(errMsg);
      console.error("❌ Failed to start Win32 hotkeys:", errMsg);
      return false;
    } finally {
      setLoading(false);
    }
  }, [isWindows]);

  // Stop Win32 hotkey manager (unhook)
  const stopWin32Hotkeys = useCallback(async (): Promise<boolean> => {
    if (!isWindows) return false;

    setLoading(true);
    setError(null);
    try {
      await invoke<void>("stop_win32_hotkeys");
      setStarted(false);
      console.log("✅ Win32 hotkey manager stopped");
      return true;
    } catch (err) {
      const errMsg = String(err);
      setError(errMsg);
      console.error("❌ Failed to stop Win32 hotkeys:", errMsg);
      return false;
    } finally {
      setLoading(false);
    }
  }, [isWindows]);

  // Register Win32 hotkey
  const registerWin32Hotkey = useCallback(async (
    name: string,
    shortcut: string
  ): Promise<boolean> => {
    if (!isWindows) {
      setError("Win32 hotkeys only available on Windows");
      return false;
    }

    setLoading(true);
    setError(null);
    try {
      await invoke<void>("register_win32_hotkey", { name, shortcut });
      console.log(`✅ Registered Win32 hotkey: ${name} = ${shortcut}`);
      return true;
    } catch (err) {
      const errMsg = String(err);
      setError(errMsg);
      console.error(`❌ Failed to register Win32 hotkey '${name}':`, errMsg);
      return false;
    } finally {
      setLoading(false);
    }
  }, [isWindows]);

  // Unregister Win32 hotkey
  const unregisterWin32Hotkey = useCallback(async (name: string): Promise<boolean> => {
    if (!isWindows) return false;

    setLoading(true);
    setError(null);
    try {
      await invoke<void>("unregister_win32_hotkey", { name });
      console.log(`✅ Unregistered Win32 hotkey: ${name}`);
      return true;
    } catch (err) {
      const errMsg = String(err);
      setError(errMsg);
      console.error(`❌ Failed to unregister Win32 hotkey '${name}':`, errMsg);
      return false;
    } finally {
      setLoading(false);
    }
  }, [isWindows]);

  // Pause Win32 hotkeys
  const pauseWin32Hotkeys = useCallback(async (): Promise<boolean> => {
    if (!isWindows) return false;

    try {
      await invoke<void>("pause_win32_hotkeys");
      console.log("⏸️  Win32 hotkeys paused");
      return true;
    } catch (err) {
      console.error("❌ Failed to pause Win32 hotkeys:", err);
      return false;
    }
  }, [isWindows]);

  // Resume Win32 hotkeys
  const resumeWin32Hotkeys = useCallback(async (): Promise<boolean> => {
    if (!isWindows) return false;

    try {
      await invoke<void>("resume_win32_hotkeys");
      console.log("▶️  Win32 hotkeys resumed");
      return true;
    } catch (err) {
      console.error("❌ Failed to resume Win32 hotkeys:", err);
      return false;
    }
  }, [isWindows]);

  // Get Win32 hotkey statistics
  const getWin32Stats = useCallback(async () => {
    if (!isWindows) return null;

    try {
      const stats = await invoke<{
        total_key_events: number;
        total_matches: number;
        registered_shortcuts: number;
      }>("get_win32_hotkey_stats");
      return stats;
    } catch (err) {
      console.error("❌ Failed to get Win32 stats:", err);
      return null;
    }
  }, [isWindows]);

  // Listen for Win32 hotkey events
  // Note: Win32 manager will emit "win32-hotkey-pressed" events
  const listenForWin32Hotkey = useCallback((callback: (name: string) => void) => {
    if (!isWindows) {
      console.warn("Win32 hotkeys not available on this platform");
      return Promise.resolve(() => {});
    }

    const unlistenPromise = listen<string>("win32-hotkey-pressed", (event) => {
      console.log("🔥 Win32 hotkey pressed:", event.payload);
      callback(event.payload);
    });

    return unlistenPromise;
  }, [isWindows]);

  // Auto-cleanup on unmount
  useEffect(() => {
    return () => {
      if (started) {
        console.log("🧹 Cleaning up Win32 hotkey manager...");
        stopWin32Hotkeys();
      }
    };
  }, [started, stopWin32Hotkeys]);

  return {
    loading,
    error,
    started,
    isWindows,
    startWin32Hotkeys,
    stopWin32Hotkeys,
    registerWin32Hotkey,
    unregisterWin32Hotkey,
    pauseWin32Hotkeys,
    resumeWin32Hotkeys,
    getWin32Stats,
    listenForWin32Hotkey,
  };
}
