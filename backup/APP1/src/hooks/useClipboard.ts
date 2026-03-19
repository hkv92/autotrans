import { useState, useCallback } from "react";
import { invoke } from "@tauri-apps/api/core";

export function useClipboard() {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Get clipboard text
  const getClipboardText = useCallback(async (): Promise<string | null> => {
    setLoading(true);
    setError(null);
    try {
      const text = await invoke<string>("get_clipboard_text");
      return text;
    } catch (err) {
      setError(err as string);
      return null;
    } finally {
      setLoading(false);
    }
  }, []);

  // Set clipboard text
  const setClipboardText = useCallback(async (text: string): Promise<boolean> => {
    setLoading(true);
    setError(null);
    try {
      await invoke<void>("set_clipboard_text", { text });
      return true;
    } catch (err) {
      setError(err as string);
      return false;
    } finally {
      setLoading(false);
    }
  }, []);

  // Clear clipboard
  const clearClipboard = useCallback(async (): Promise<boolean> => {
    setLoading(true);
    setError(null);
    try {
      await invoke<void>("clear_clipboard");
      return true;
    } catch (err) {
      setError(err as string);
      return false;
    } finally {
      setLoading(false);
    }
  }, []);

  return {
    loading,
    error,
    getClipboardText,
    setClipboardText,
    clearClipboard,
  };
}
