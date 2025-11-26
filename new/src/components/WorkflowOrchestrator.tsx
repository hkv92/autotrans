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

  // Add refs to prevent duplicate workflow execution
  const isTranslating = useRef(false);
  const isReplacing = useRef(false);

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
    // Prevent duplicate execution
    if (isTranslating.current) {
      console.log("⏭️  [Workflow] Translation already in progress, skipping");
      return;
    }
    
    isTranslating.current = true;
    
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
    } finally {
      isTranslating.current = false;
    }
  }, [getClipboardText, translateSmart, settings]);

  // Handle replace hotkey - auto-paste workflow
  const handleReplaceHotkey = useCallback(async () => {
    // Prevent duplicate execution
    if (isReplacing.current) {
      console.log("⏭️  [REPLACE] Already in progress, skipping");
      return;
    }
    
    isReplacing.current = true;
    
    try {
      console.log("═══════════════════════════════════════════");
      console.log("🔄 [REPLACE WORKFLOW] STARTING...");
      console.log("═══════════════════════════════════════════");
      debugLog("Workflow", "🔄 Starting REPLACE workflow...");

      // Step 1: Get clipboard text (user must copy BEFORE pressing hotkey)
      console.log("📋 [REPLACE] Step 1/4: Getting clipboard text...");
      console.log("   ℹ️  NOTE: You must SELECT + COPY (Ctrl+C) text BEFORE pressing replace hotkey!");
      
      const clipboardText = await getClipboardText();
      
      if (!clipboardText || !clipboardText.trim()) {
        console.error("❌ [REPLACE] No text in clipboard!");
        console.error("   Please follow these steps:");
        console.error("   1. SELECT text in your editor");
        console.error("   2. Press Ctrl+C to copy");
        console.error("   3. Press Ctrl+Shift+O to replace");
        return;
      }

      console.log("✅ [REPLACE] Clipboard retrieved:", {
        length: clipboardText.length,
        preview: clipboardText.substring(0, 50) + "...",
        fullText: clipboardText
      });

      if (!settings) {
        console.error("❌ [REPLACE] No settings available!");
        return;
      }

      // Step 2: Translate text
      console.log("🌐 [REPLACE] Step 2/4: Translating text...");
      console.log("   Original:", clipboardText.substring(0, 50));
      console.log("   Languages:", settings.primary_language, "→", settings.secondary_language);
      
      const translationResult = await translateSmart(
        clipboardText.trim(),
        settings.primary_language,
        settings.secondary_language
      );

      if (!translationResult) {
        console.error("❌ [REPLACE] Translation failed!");
        return;
      }

      console.log("✅ [REPLACE] Translation completed:", {
        from: translationResult.source_language,
        to: translationResult.target_language,
        original: clipboardText.substring(0, 50) + "...",
        translated: translationResult.translated_text.substring(0, 50) + "...",
        duration: translationResult.duration_ms + "ms"
      });

      // Step 3: Set clipboard with translated text
      console.log("📝 [REPLACE] Step 3/4: Setting clipboard with translation...");
      const setSuccess = await setClipboardText(translationResult.translated_text);
      
      if (!setSuccess) {
        console.error("❌ [REPLACE] Failed to set clipboard!");
        return;
      }
      
      console.log("✅ [REPLACE] Clipboard updated with translated text");

      // Step 4: Simulate Ctrl+V to paste (replace selected text)
      console.log("⌨️  [REPLACE] Step 4/4: Simulating Ctrl+V paste...");
      console.log("   NOTE: Make sure target editor has focus!");
      
      const { invoke } = await import("@tauri-apps/api/core");
      
      try {
        await invoke("simulate_paste");
        console.log("✅ [REPLACE] Paste command sent to backend successfully");
        console.log("   Check backend logs for keyboard simulation details");
      } catch (pasteError) {
        console.error("❌ [REPLACE] Paste command failed:", pasteError);
        throw pasteError;
      }

      console.log("═══════════════════════════════════════════");
      console.log("✅ [REPLACE WORKFLOW] COMPLETED!");
      console.log("   Original:", clipboardText.substring(0, 40));
      console.log("   Translated:", translationResult.translated_text.substring(0, 40));
      console.log("   Now press Ctrl+V in your editor to paste!");
      console.log("═══════════════════════════════════════════");
      debugLog("Workflow", "✅ REPLACE workflow completed!");
    } catch (error) {
      console.error("═══════════════════════════════════════════");
      console.error("❌ [REPLACE WORKFLOW] FAILED!");
      console.error("Error:", error);
      console.error("═══════════════════════════════════════════");
      debugError("Workflow", "Failed to execute REPLACE workflow", error);
    } finally {
      isReplacing.current = false;
    }
  }, [getClipboardText, setClipboardText, translateSmart, settings]);

  // Initialize both hotkeys on mount - ONLY ONCE
  useEffect(() => {
    console.log("🔧 [Workflow] Initialize effect running", { 
      hasSettings: !!settings, 
      isInitialized: isInitialized.current,
      translate: settings?.translate_shortcut,
      replace: settings?.replace_shortcut
    });
    
    // Guard: Skip if already initialized OR no settings
    if (isInitialized.current) {
      console.log("⏭️  [Workflow] Already initialized, skipping");
      return;
    }
    
    if (!settings) {
      console.log("⏭️  [Workflow] No settings yet, waiting...");
      return;
    }

    const initializeHotkeys = async () => {
      console.log("🎹 [Workflow] === INITIALIZING HOTKEYS (ONCE) ===");
      debugLog("Workflow", "Initializing hotkeys");
      
      // Mark as initialized IMMEDIATELY to prevent race condition
      isInitialized.current = true;
      
      // First, unregister any existing hotkeys to avoid conflicts
      console.log("🗑️  [Workflow] Step 1: Unregistering old hotkeys...");
      await unregisterHotkey();
      
      // Register translate hotkey
      console.log("🎹 [Workflow] Step 2: Registering TRANSLATE hotkey:", settings.translate_shortcut);
      const translateSuccess = await registerHotkey(settings.translate_shortcut);
      
      if (translateSuccess) {
        console.log("✅ [Workflow] Translate hotkey registered:", settings.translate_shortcut);
      } else {
        console.error("❌ [Workflow] Failed to register translate hotkey");
      }
      
      // Register replace hotkey (if different from translate)
      if (settings.replace_shortcut && settings.replace_shortcut !== settings.translate_shortcut) {
        console.log("🎹 [Workflow] Step 3: Registering REPLACE hotkey:", settings.replace_shortcut);
        const replaceSuccess = await registerHotkey(settings.replace_shortcut);
        
        if (replaceSuccess) {
          console.log("✅ [Workflow] Replace hotkey registered:", settings.replace_shortcut);
        } else {
          console.error("❌ [Workflow] Failed to register replace hotkey");
        }
      } else {
        console.log("⏭️  [Workflow] Step 3: Skipping replace hotkey (same as translate or not set)");
      }
      
      console.log("🎉 [Workflow] === HOTKEYS INITIALIZATION COMPLETE ===");
      debugLog("Workflow", "✓ Hotkeys registered", {
        translate: settings.translate_shortcut,
        replace: settings.replace_shortcut
      });
    };

    initializeHotkeys();
    
    // Cleanup on unmount
    return () => {
      console.log("🧹 [Workflow] Unmounting - unregistering hotkeys");
      unregisterHotkey();
      isInitialized.current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [settings?.translate_shortcut, settings?.replace_shortcut]); // Re-run if hotkeys change

  // Listen for hotkey events and trigger appropriate workflow
  // Use ref to track if listener is already setup to prevent multiple listeners
  const listenerSetup = useRef(false);
  
  useEffect(() => {
    console.log("👂 [Workflow] Listener effect running", { 
      hasSettings: !!settings,
      listenerSetup: listenerSetup.current,
      translate: settings?.translate_shortcut,
      replace: settings?.replace_shortcut
    });
    
    if (listenerSetup.current) {
      console.log("⏭️  [Workflow] Listener already setup, skipping");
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
      console.log("🎧 [Workflow] === SETTING UP HOTKEY LISTENER ===");
      debugLog("Workflow", "Setting up hotkey listener...");
      
      const normalizedTranslate = normalizeShortcut(settings.translate_shortcut);
      const normalizedReplace = normalizeShortcut(settings.replace_shortcut);
      console.log("🔑 [Workflow] Normalized shortcuts:", {
        translate: { original: settings.translate_shortcut, normalized: normalizedTranslate },
        replace: { original: settings.replace_shortcut, normalized: normalizedReplace }
      });
      
      unlistenPromise = listenForHotkey(async (shortcut) => {
        console.log("🔥 [Workflow] ═══ HOTKEY EVENT RECEIVED ═══");
        console.log("🔥 [Workflow] Received:", shortcut);
        debugLog("Workflow", "🔥 Hotkey triggered!", shortcut);
        
        const normalizedReceived = normalizeShortcut(shortcut);
        console.log("🔍 [Workflow] Comparing:", {
          received: shortcut,
          normalized: normalizedReceived,
          translate: normalizedTranslate,
          replace: normalizedReplace,
          matchTranslate: normalizedReceived === normalizedTranslate,
          matchReplace: normalizedReceived === normalizedReplace
        });
        
        // Determine which workflow to trigger based on normalized shortcut
        if (normalizedReceived === normalizedReplace) {
          console.log("🔄 [Workflow] ✅ MATCH REPLACE - Triggering REPLACE workflow");
          await handleReplaceHotkey();
        } else if (normalizedReceived === normalizedTranslate) {
          console.log("🌐 [Workflow] ✅ MATCH TRANSLATE - Triggering TRANSLATE workflow");
          await handleTranslateHotkey();
        } else {
          console.log("⚠️  [Workflow] ❌ NO MATCH - Unknown hotkey:", shortcut);
        }
      });
      
      listenerSetup.current = true;
      console.log("✅ [Workflow] === LISTENER SETUP COMPLETE ===");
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
  }, [settings?.translate_shortcut, settings?.replace_shortcut]); // Re-run when settings or shortcuts change

  // This component doesn't render anything
  return null;
}
