import { useEffect, useRef, useCallback } from "react";
import { useSettings } from "@/hooks/useSettings";
import { useHotkey } from "@/hooks/useHotkey";
import { useClipboard } from "@/hooks/useClipboard";
import { useTranslation } from "@/hooks/useTranslation";
import { openPopupWindow } from "@/lib/window";
import { debugLog, debugError } from "@/lib/debug";

/**
 * WorkflowOrchestrator - Manages the full translation workflow
 * Two workflows:
 * 1. Translate: Hotkey Press → Get Clipboard → Translate → Show Popup
 * 2. Replace: Hotkey Press → Get Clipboard → Translate → Set Clipboard → Paste → Show Popup
 */
export function WorkflowOrchestrator() {
  const { settings } = useSettings();
  const { registerHotkey, unregisterHotkey, listenForHotkey } = useHotkey();
  const { getClipboardText, setClipboardText } = useClipboard();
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

  // Handle translate hotkey - show popup workflow
  const handleTranslateHotkey = useCallback(async () => {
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

  // Handle replace hotkey - auto-paste workflow
  const handleReplaceHotkey = useCallback(async () => {
    try {
      console.log("🔄 [Workflow] Starting REPLACE workflow...");
      debugLog("Workflow", "🔄 Starting REPLACE workflow...");

      // Step 1: Get clipboard text
      console.log("📋 [Workflow] Step 1: Getting clipboard text...");
      const clipboardText = await getClipboardText();
      
      if (!clipboardText || !clipboardText.trim()) {
        console.log("⚠️  [Workflow] No text in clipboard");
        return;
      }

      console.log("✓ [Workflow] Clipboard text retrieved:", {
        length: clipboardText.length,
        preview: clipboardText.substring(0, 50) + "..."
      });

      if (!settings) {
        console.error("❌ [Workflow] No settings available!");
        return;
      }

      // Step 2: Translate text
      console.log("🌐 [Workflow] Step 2: Translating text...");
      const translationResult = await translateSmart(
        clipboardText.trim(),
        settings.primary_language,
        settings.secondary_language
      );

      if (!translationResult) {
        console.error("❌ [Workflow] Translation failed!");
        return;
      }

      console.log("✓ [Workflow] Translation completed:", {
        from: translationResult.source_language,
        to: translationResult.target_language,
        result: translationResult.translated_text.substring(0, 50) + "..."
      });

      // Step 3: Set clipboard with translated text
      console.log("📝 [Workflow] Step 3: Setting clipboard with translation...");
      await setClipboardText(translationResult.translated_text);
      console.log("✓ [Workflow] Clipboard updated with translation");

      // Step 4: Simulate Ctrl+V to paste (replace selected text)
      console.log("⌨️  [Workflow] Step 4: Simulating Ctrl+V paste...");
      const { invoke } = await import("@tauri-apps/api/core");
      await invoke("simulate_paste");
      console.log("✓ [Workflow] Paste simulated successfully");

      // Step 5: Show popup with result (optional, for confirmation)
      console.log("🪟 [Workflow] Step 5: Opening popup with result...");
      await openPopupWindow(translationResult);
      
      console.log("✅ [Workflow] REPLACE workflow completed successfully!");
      debugLog("Workflow", "✅ REPLACE workflow completed!");
    } catch (error) {
      console.error("❌ [Workflow] Failed to execute REPLACE workflow:", error);
      debugError("Workflow", "Failed to execute REPLACE workflow", error);
    }
  }, [getClipboardText, setClipboardText, translateSmart, settings]);

  // Initialize both hotkeys on mount - ONLY ONCE
  useEffect(() => {
    console.log("🔧 [Workflow] Initialize effect running", { settings, isInitialized: isInitialized.current });
    if (!settings || isInitialized.current) {
      console.log("⏭️  [Workflow] Skipping init - already initialized or no settings");
      return;
    }

    const initializeHotkeys = async () => {
      console.log("🎹 [Workflow] Initializing hotkeys...");
      debugLog("Workflow", "Initializing hotkeys");
      
      // First, unregister any existing hotkeys to avoid conflicts
      console.log("🗑️  [Workflow] Unregistering old hotkeys first...");
      await unregisterHotkey();
      
      // Register translate hotkey
      console.log("🎹 [Workflow] Registering TRANSLATE hotkey:", settings.translate_shortcut);
      const translateSuccess = await registerHotkey(settings.translate_shortcut);
      
      if (translateSuccess) {
        console.log("✓ [Workflow] Translate hotkey registered successfully");
      } else {
        console.error("✗ [Workflow] Failed to register translate hotkey");
      }
      
      // Register replace hotkey (if different from translate)
      if (settings.replace_shortcut && settings.replace_shortcut !== settings.translate_shortcut) {
        console.log("🎹 [Workflow] Registering REPLACE hotkey:", settings.replace_shortcut);
        const replaceSuccess = await registerHotkey(settings.replace_shortcut);
        
        if (replaceSuccess) {
          console.log("✓ [Workflow] Replace hotkey registered successfully");
        } else {
          console.error("✗ [Workflow] Failed to register replace hotkey");
        }
      } else {
        console.log("⏭️  [Workflow] Replace hotkey same as translate or not set, skipping");
      }
      
      debugLog("Workflow", "✓ Hotkeys registered", {
        translate: settings.translate_shortcut,
        replace: settings.replace_shortcut
      });
      isInitialized.current = true;
    };

    initializeHotkeys();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []); // EMPTY DEPS - only run once on mount

  // Listen for hotkey events and trigger appropriate workflow
  // Use ref to track if listener is already setup to prevent multiple listeners
  const listenerSetup = useRef(false);
  
  useEffect(() => {
    console.log("👂 [Workflow] Listener effect running", { listenerSetup: listenerSetup.current });
    if (listenerSetup.current) {
      console.log("⏭️  [Workflow] Skipping listener setup - already setup");
      return;
    }
    
    if (!settings) {
      console.log("⏭️  [Workflow] Waiting for settings...");
      return;
    }

    let unlistenPromise: Promise<() => void>;

    // Normalize shortcut format for comparison
    // Tauri emits: "shift+control+KeyR"
    // Settings has: "CommandOrControl+Shift+R"
    const normalizeShortcut = (shortcut: string): string => {
      return shortcut
        .toLowerCase()
        .replace(/commandorcontrol/g, 'control')
        .replace(/\+/g, '')
        .replace(/key/g, '')
        .split('')
        .sort()
        .join('');
    };

    const setupListener = async () => {
      console.log("🎧 [Workflow] Setting up hotkey listener for both workflows...");
      debugLog("Workflow", "Setting up hotkey listener...");
      
      const normalizedTranslate = normalizeShortcut(settings.translate_shortcut);
      const normalizedReplace = normalizeShortcut(settings.replace_shortcut);
      console.log("🔑 [Workflow] Normalized shortcuts:", {
        translate: { original: settings.translate_shortcut, normalized: normalizedTranslate },
        replace: { original: settings.replace_shortcut, normalized: normalizedReplace }
      });
      
      unlistenPromise = listenForHotkey(async (shortcut) => {
        console.log("🔥 [Workflow] Hotkey triggered in frontend!", shortcut);
        debugLog("Workflow", "🔥 Hotkey triggered!", shortcut);
        
        const normalizedReceived = normalizeShortcut(shortcut);
        console.log("🔍 [Workflow] Comparing:", {
          received: shortcut,
          normalized: normalizedReceived,
          translate: normalizedTranslate,
          replace: normalizedReplace
        });
        
        // Determine which workflow to trigger based on normalized shortcut
        if (normalizedReceived === normalizedReplace) {
          console.log("🔄 [Workflow] Triggering REPLACE workflow");
          await handleReplaceHotkey();
        } else if (normalizedReceived === normalizedTranslate) {
          console.log("🌐 [Workflow] Triggering TRANSLATE workflow");
          await handleTranslateHotkey();
        } else {
          console.log("⚠️  [Workflow] Unknown hotkey:", shortcut);
        }
      });
      
      listenerSetup.current = true;
      console.log("✓ [Workflow] Listener setup complete for both workflows");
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
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []); // EMPTY DEPS - only run once on mount

  // This component doesn't render anything
  return null;
}
