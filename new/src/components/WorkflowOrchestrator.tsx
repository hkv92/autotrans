import { useEffect, useRef, useCallback } from "react";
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
  const { registerHotkey, unregisterHotkey, listenForHotkey } = useHotkey();
  const { getClipboardText } = useClipboard();
  const { translateSmart } = useTranslation();
  const isInitialized = useRef(false);
  const popupPreloaded = useRef(false);

  console.log("🔷 WorkflowOrchestrator mounted/re-rendered");

  // Preload popup window on startup to avoid delay on first translation
  useEffect(() => {
    if (popupPreloaded.current) return;
    
    const preloadPopup = async () => {
      console.log("🚀 [Workflow] Preloading popup window for instant response...");
      try {
        const { preloadPopupWindow } = await import("@/lib/window");
        await preloadPopupWindow();
        popupPreloaded.current = true;
        console.log("✓ [Workflow] Popup preloaded and ready");
      } catch (e) {
        console.error("❌ [Workflow] Failed to preload popup:", e);
      }
    };
    
    preloadPopup();
  }, []);

  // Handle hotkey press - full workflow
  const handleHotkeyPress = useCallback(async () => {
    try {
      console.log("🚀 [Workflow] Starting translation workflow...");
      debugLog("Workflow", "🚀 Starting translation workflow...");

      // Step 1: Get clipboard text
      console.log("📋 [Workflow] Step 1: Getting clipboard text...");
      debugLog("Workflow", "📋 Step 1: Getting clipboard text...");
      const clipboardText = await getClipboardText();
      
      if (!clipboardText || !clipboardText.trim()) {
        console.log("⚠️  [Workflow] No text in clipboard");
        debugLog("Workflow", "⚠️  No text in clipboard");
        return;
      }

      console.log("✓ [Workflow] Clipboard text retrieved:", {
        length: clipboardText.length,
        preview: clipboardText.substring(0, 50) + "..."
      });
      debugLog("Workflow", "✓ Clipboard text retrieved", {
        length: clipboardText.length,
        preview: clipboardText.substring(0, 50) + "..."
      });

      if (!settings) {
        console.error("❌ [Workflow] No settings available!");
        return;
      }

      // Step 2: Translate text BEFORE opening popup
      console.log("🌐 [Workflow] Step 2: Translating text...");
      debugLog("Workflow", "🌐 Step 2: Translating text...");
      const translationResult = await translateSmart(
        clipboardText.trim(),
        settings.primary_language,
        settings.secondary_language
      );

      if (!translationResult) {
        console.error("❌ [Workflow] Translation failed!");
        debugError("Workflow", "Translation failed");
        return;
      }

      console.log("✓ [Workflow] Translation completed:", {
        from: translationResult.source_language,
        to: translationResult.target_language,
        duration: translationResult.duration_ms + "ms"
      });
      debugLog("Workflow", "✓ Translation completed", translationResult);

      // Step 3: Open popup with result
      console.log("🪟 [Workflow] Step 3: Opening popup with result...");
      debugLog("Workflow", "🪟 Step 3: Opening popup...");
      await openPopupWindow(translationResult);
      
      console.log("✅ [Workflow] Workflow completed successfully!");
      debugLog("Workflow", "✅ Workflow completed successfully!");
    } catch (error) {
      console.error("❌ [Workflow] Failed to execute workflow:", error);
      debugError("Workflow", "Failed to execute workflow", error);
    }
  }, [getClipboardText, translateSmart, settings]);

  // Initialize hotkey on mount
  useEffect(() => {
    console.log("🔧 [Workflow] Initialize effect running", { settings, isInitialized: isInitialized.current });
    if (!settings || isInitialized.current) {
      console.log("⏭️  [Workflow] Skipping init - already initialized or no settings");
      return;
    }

    const initializeHotkey = async () => {
      console.log("🎹 [Workflow] Initializing hotkey:", settings.translate_shortcut);
      debugLog("Workflow", "Initializing hotkey", settings.translate_shortcut);
      
      // First, unregister any existing hotkey to avoid conflicts
      console.log("🗑️  [Workflow] Unregistering old hotkey first...");
      await unregisterHotkey();
      
      // Register translate hotkey
      const success = await registerHotkey(settings.translate_shortcut);
      
      if (success) {
        console.log("✓ [Workflow] Hotkey registered successfully");
        debugLog("Workflow", "✓ Hotkey registered successfully");
        isInitialized.current = true;
      } else {
        console.error("✗ [Workflow] Failed to register hotkey - but continuing anyway");
        debugError("Workflow", "✗ Failed to register hotkey");
        // Set initialized anyway to prevent infinite loop
        isInitialized.current = true;
      }
    };

    initializeHotkey();
  }, [settings, registerHotkey, unregisterHotkey]);

  // Listen for hotkey events and trigger workflow
  // Use ref to track if listener is already setup to prevent multiple listeners
  const listenerSetup = useRef(false);
  
  useEffect(() => {
    console.log("👂 [Workflow] Listener effect running", { settings, listenerSetup: listenerSetup.current });
    if (!settings || listenerSetup.current) {
      console.log("⏭️  [Workflow] Skipping listener setup - already setup or no settings");
      return;
    }

    let unlistenPromise: Promise<() => void>;

    const setupListener = async () => {
      console.log("🎧 [Workflow] Setting up hotkey listener...");
      debugLog("Workflow", "Setting up hotkey listener...");
      
      unlistenPromise = listenForHotkey(async (shortcut) => {
        console.log("🔥 [Workflow] Hotkey triggered in frontend!", shortcut);
        debugLog("Workflow", "🔥 Hotkey triggered!", shortcut);
        await handleHotkeyPress();
      });
      
      listenerSetup.current = true;
      console.log("✓ [Workflow] Listener setup complete and marked as active");
    };

    setupListener();

    // Cleanup only on unmount
    return () => {
      console.log("🧹 [Workflow] Component unmounting - cleaning up listener");
      if (unlistenPromise) {
        unlistenPromise.then(unlisten => unlisten());
      }
      listenerSetup.current = false;
    };
  }, [settings, listenForHotkey, handleHotkeyPress]);

  // This component doesn't render anything
  return null;
}
