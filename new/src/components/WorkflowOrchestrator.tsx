import { useEffect, useRef } from "react";
import { useSettings } from "@/hooks/useSettings";
import { useHotkey } from "@/hooks/useHotkey";
import { useClipboard } from "@/hooks/useClipboard";
import { useTranslation } from "@/hooks/useTranslation";
import { openPopupWindow } from "@/lib/window";
import { debugLog, debugError } from "@/lib/debug";

/**
 * WorkflowOrchestrator - Manages the full translation workflow
 * Hotkey Press → Get Clipboard → Translate → Show Popup
 */
export function WorkflowOrchestrator() {
  const { settings } = useSettings();
  const { registerHotkey, listenForHotkey } = useHotkey();
  const { getClipboardText } = useClipboard();
  const isInitialized = useRef(false);

  // Initialize hotkey on mount
  useEffect(() => {
    if (!settings || isInitialized.current) return;

    const initializeHotkey = async () => {
      debugLog("Workflow", "Initializing hotkey", settings.translate_shortcut);
      
      // Register translate hotkey
      const success = await registerHotkey(settings.translate_shortcut);
      
      if (success) {
        debugLog("Workflow", "✓ Hotkey registered successfully");
        isInitialized.current = true;
      } else {
        debugError("Workflow", "✗ Failed to register hotkey");
      }
    };

    initializeHotkey();
  }, [settings, registerHotkey]);

  // Listen for hotkey events and trigger workflow
  useEffect(() => {
    if (!settings) return;

    let unlistenPromise: Promise<() => void>;

    const setupListener = async () => {
      debugLog("Workflow", "Setting up hotkey listener...");
      
      unlistenPromise = listenForHotkey(async (shortcut) => {
        debugLog("Workflow", "🔥 Hotkey triggered!", shortcut);
        await handleHotkeyPress();
      });
    };

    setupListener();

    // Cleanup
    return () => {
      if (unlistenPromise) {
        unlistenPromise.then(unlisten => unlisten());
      }
    };
  }, [settings, listenForHotkey]);

  // Handle hotkey press - full workflow
  const handleHotkeyPress = async () => {
    try {
      debugLog("Workflow", "🚀 Starting translation workflow...");

      // Step 1: Get clipboard text
      debugLog("Workflow", "📋 Step 1: Getting clipboard text...");
      const clipboardText = await getClipboardText();
      
      if (!clipboardText || !clipboardText.trim()) {
        debugLog("Workflow", "⚠️  No text in clipboard");
        return;
      }

      debugLog("Workflow", "✓ Clipboard text retrieved", {
        length: clipboardText.length,
        preview: clipboardText.substring(0, 50) + "..."
      });

      // Step 2: Open popup (it will handle translation)
      debugLog("Workflow", "🪟 Step 2: Opening popup window...");
      await openPopupWindow();
      
      debugLog("Workflow", "✅ Workflow completed successfully!");
    } catch (error) {
      debugError("Workflow", "Failed to execute workflow", error);
    }
  };

  // This component doesn't render anything
  return null;
}
