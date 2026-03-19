import { useEffect, useRef, useCallback, useState } from "react";
import { useSettings } from "@/contexts/SettingsContext";
import { useHotkey } from "@/hooks/useHotkey";
import { useWin32Hotkey } from "@/hooks/useWin32Hotkey";
import { useClipboard } from "@/hooks/useClipboard";
import { useTranslation } from "@/hooks/useTranslation";
import { openPopupWindow } from "@/lib/window";
import { debugLog, debugError } from "@/lib/debug";

/**
 * WorkflowOrchestrator - Manages the full translation workflow
 * Supports TWO hotkey systems:
 * - Plugin-based (cross-platform, limited)
 * - Win32 (Windows-only, full control)
 * 
 * Two workflows:
 * 1. Translate: Hotkey Press → Get Clipboard → Translate → Show Popup
 * 2. Replace: Hotkey Press → Get Clipboard → Translate → Set Clipboard → Paste → Show Popup
 */
export function WorkflowOrchestrator() {
  const { settings, updateSettings } = useSettings();
  const { registerHotkey, unregisterHotkey, listenForHotkey } = useHotkey();
  const { 
    isWindows,
    startWin32Hotkeys, 
    stopWin32Hotkeys,
    registerWin32Hotkey, 
    listenForWin32Hotkey 
  } = useWin32Hotkey();
  const { getClipboardText, setClipboardText } = useClipboard();
  const { translateSmart } = useTranslation();
  const isInitialized = useRef(false);
  const previousShortcuts = useRef<{
    translate?: string;
    replace?: string;
  }>({});
  const [detectedMode, setDetectedMode] = useState<'plugin' | 'win32' | null>(null);
  const [autoDetectComplete, setAutoDetectComplete] = useState(false);

  console.log("🔷 WorkflowOrchestrator mounted/re-rendered", {
    useWin32: settings?.use_win32_hotkeys,
    isWindows,
    detectedMode,
    autoDetectComplete
  });

  // Add refs to prevent duplicate workflow execution
  const isTranslating = useRef(false);
  const isReplacing = useRef(false);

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
      console.log("   Using Windows API auto-copy (like 11old)");
      console.log("═══════════════════════════════════════════");
      debugLog("Workflow", "🔄 Starting REPLACE workflow...");

      // Step 1: AUTO-COPY selected text (like 11old)
      console.log("╔═══════════════════════════════════════════════════════════════");
      console.log("║ ✂️  [REPLACE] Step 1/5: Auto-copying selected text");
      console.log("╚═══════════════════════════════════════════════════════════════");
      const { invoke } = await import("@tauri-apps/api/core");
      
      const copyStartTime = performance.now();
      try {
        await invoke("simulate_copy");
        const copyElapsed = performance.now() - copyStartTime;
        console.log("╔═══════════════════════════════════════════════════════════════");
        console.log("║ ✅ [REPLACE] Copy command sent successfully");
        console.log(`║ ⏱️  [REPLACE] invoke() took: ${copyElapsed.toFixed(2)}ms`);
        console.log("╚═══════════════════════════════════════════════════════════════");
      } catch (copyError) {
        console.error("❌ [REPLACE] Copy command failed:", copyError);
        throw copyError;
      }
      
      // Step 2: Wait for clipboard to update (50ms - backend waits 100ms)
      console.log("╔═══════════════════════════════════════════════════════════════");
      console.log("║ ⏳ [REPLACE] Step 2/5: Waiting 50ms for clipboard update");
      console.log("║    (Backend keybd_event + 100ms wait already done)");
      console.log("╚═══════════════════════════════════════════════════════════════");
      const waitStartTime = performance.now();
      await new Promise(resolve => setTimeout(resolve, 50));
      const waitElapsed = performance.now() - waitStartTime;
      console.log(`⏱️  [REPLACE] Wait completed: ${waitElapsed.toFixed(2)}ms`);
      
      // Step 3: Get clipboard text (now contains auto-copied text)
      console.log("╔═══════════════════════════════════════════════════════════════");
      console.log("║ 📋 [REPLACE] Step 3/5: Getting clipboard text");
      console.log("╚═══════════════════════════════════════════════════════════════");
      const clipboardStartTime = performance.now();
      const clipboardText = await getClipboardText();
      const clipboardElapsed = performance.now() - clipboardStartTime;
      console.log(`⏱️  [REPLACE] Clipboard read took: ${clipboardElapsed.toFixed(2)}ms`);
      
      if (!clipboardText || !clipboardText.trim()) {
        console.error("❌ [REPLACE] No text in clipboard after auto-copy!");
        console.error("   Make sure you SELECT text before pressing replace hotkey");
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

      // Step 4: Translate text
      console.log("🌐 [REPLACE] Step 4/5: Translating text...");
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

      // Step 5: Set clipboard with translated text
      console.log("📝 [REPLACE] Step 5/5: Setting clipboard with translation...");
      const setSuccess = await setClipboardText(translationResult.translated_text);
      
      if (!setSuccess) {
        console.error("❌ [REPLACE] Failed to set clipboard!");
        return;
      }
      
      console.log("✅ [REPLACE] Clipboard updated with translated text");
      
      // Wait for clipboard to update before paste (same as 11old: 100ms)
      console.log("⏳ [REPLACE] Waiting 100ms before paste (11old timing)...");
      await new Promise(resolve => setTimeout(resolve, 100));

      // Step 6: Simulate Ctrl+V to paste (replace selected text)
      console.log("⌨️  [REPLACE] Step 6/5: Simulating Ctrl+V paste...");
      console.log("   NOTE: Make sure target editor has focus!");
      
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
      console.log("   Method: Windows API auto-copy (like 11old)");
      console.log("   Original:", clipboardText.substring(0, 40));
      console.log("   Translated:", translationResult.translated_text.substring(0, 40));
      console.log("   Text should be replaced automatically!");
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

  // Initialize hotkeys - Re-runs when settings change to update bindings
  useEffect(() => {
    console.log("🔧 [Workflow] Initialize effect running", { 
      hasSettings: !!settings, 
      isInitialized: isInitialized.current,
      translate: settings?.translate_shortcut,
      replace: settings?.replace_shortcut,
      win32Translate: settings?.win32_translate_shortcut,
      win32Replace: settings?.win32_replace_shortcut
    });
    
    if (!settings) {
      console.log("⏭️  [Workflow] No settings yet, waiting...");
      return;
    }

    const isFirstInit = !isInitialized.current;
    const useWin32 = settings.use_win32_hotkeys && isWindows;
    
    const initializeHotkeys = async () => {
      if (isFirstInit) {
        console.log("🎹 [Workflow] === FIRST INITIALIZATION ===");
        
        // AUTO-DETECT MODE on first init (only if not already detected)
        if (!autoDetectComplete && isWindows) {
          console.log("🔍 [Auto-Detect] Starting hotkey mode detection...");
          
          // Try Plugin mode first (recommended)
          console.log("🔌 [Auto-Detect] Trying Plugin mode...");
          const testShortcut = "Ctrl+Shift+T";
          const pluginSuccess = await registerHotkey(testShortcut);
          
          if (pluginSuccess) {
            console.log("✅ [Auto-Detect] Plugin mode works!");
            setDetectedMode('plugin');
            setAutoDetectComplete(true);
            
            // Save detected mode to settings (if different)
            if (settings.use_win32_hotkeys !== false) {
              await updateSettings({ use_win32_hotkeys: false });
              console.log("💾 [Auto-Detect] Saved plugin mode to settings");
            }
            
            // Continue with plugin mode init below
          } else {
            console.warn("⚠️  [Auto-Detect] Plugin mode failed, trying Win32...");
            
            // Fallback to Win32 mode
            const win32Started = await startWin32Hotkeys();
            if (win32Started) {
              const win32Success = await registerWin32Hotkey("translate", testShortcut);
              if (win32Success) {
                console.log("✅ [Auto-Detect] Win32 mode works!");
                setDetectedMode('win32');
                setAutoDetectComplete(true);
                
                // Save detected mode to settings
                if (settings.use_win32_hotkeys !== true) {
                  await updateSettings({ use_win32_hotkeys: true });
                  console.log("💾 [Auto-Detect] Saved win32 mode to settings");
                }
              } else {
                console.error("❌ [Auto-Detect] Win32 mode also failed!");
              }
            }
          }
        }
      } else {
        console.log("🔄 [Workflow] === RE-REGISTERING HOTKEYS (Settings Changed) ===");
      }
      
      console.log(`🎹 [Workflow] Mode: ${useWin32 ? '🪟 WIN32' : '🔌 PLUGIN'}`);
      debugLog("Workflow", isFirstInit ? "First init" : "Re-registering hotkeys", { 
        mode: useWin32 ? 'Win32' : 'Plugin' 
      });
      
      // Mark as initialized
      isInitialized.current = true;
      
      if (useWin32) {
        // ===== WIN32 MODE =====
        const tShortcut = settings.win32_translate_shortcut || settings.translate_shortcut || "Ctrl+Shift+T";
        const rShortcut = settings.win32_replace_shortcut || settings.replace_shortcut || "Ctrl+Shift+R";
        
        const translateChanged = previousShortcuts.current.translate !== tShortcut;
        const replaceChanged = previousShortcuts.current.replace !== rShortcut;
        
        if (isFirstInit) {
          console.log("🪟 [Win32] Starting Win32 hotkey manager...");
          const started = await startWin32Hotkeys();
          if (!started) {
            console.error("❌ [Win32] Failed to start manager");
            return;
          }
          console.log("✅ [Win32] Manager started");
          
          // Register both hotkeys
          console.log("🪟 [Win32] Registering TRANSLATE:", tShortcut);
          await registerWin32Hotkey("translate", tShortcut);
          console.log("✅ [Win32] Translate registered");
          
          if (rShortcut && rShortcut !== tShortcut) {
            console.log("🪟 [Win32] Registering REPLACE:", rShortcut);
            await registerWin32Hotkey("replace", rShortcut);
            console.log("✅ [Win32] Replace registered");
          }
        } else {
          // Re-registration: win-hotkeys crate doesn't support this properly
          // User must restart app for hotkey changes to take effect
          if (translateChanged || replaceChanged) {
            console.warn("⚠️  [Win32] Hotkey shortcuts changed, but win-hotkeys doesn't support runtime re-registration");
            console.warn("    Please RESTART the app for changes to take effect");
            console.warn("    Old translate:", previousShortcuts.current.translate, "→ New:", tShortcut);
            console.warn("    Old replace:", previousShortcuts.current.replace, "→ New:", rShortcut);
            
            // Show user-friendly notification
            alert(
              "⚠️ Thay đổi phím tắt\n\n" +
              "Phím tắt đã được lưu, nhưng cần KHỞI ĐỘNG LẠI ỨNG DỤNG để áp dụng.\n\n" +
              `Phím dịch cũ: ${previousShortcuts.current.translate}\n` +
              `Phím dịch mới: ${tShortcut}\n\n` +
              "Vui lòng đóng và mở lại ứng dụng."
            );
          }
        }
        
        // Store current shortcuts
        previousShortcuts.current.translate = tShortcut;
        previousShortcuts.current.replace = rShortcut;
        
        console.log("🎉 [Win32] === WIN32 HOTKEYS READY ===");
      } else {
        // ===== PLUGIN MODE =====
        console.log("🔌 [Plugin] Unregistering old hotkeys...");
        await unregisterHotkey();
        
        // Register translate hotkey (default: Ctrl+Shift+T)
        const translateShortcut = settings.translate_shortcut || "Ctrl+Shift+T";
        console.log("🔌 [Plugin] Registering TRANSLATE:", translateShortcut);
        const translateSuccess = await registerHotkey(translateShortcut);
        
        if (translateSuccess) {
          console.log("✅ [Plugin] Translate hotkey registered");
        } else {
          console.error("❌ [Plugin] Failed to register translate hotkey");
        }
        
        // Register replace hotkey (default: Ctrl+Shift+R, if different from translate)
        const replaceShortcut = settings.replace_shortcut || "Ctrl+Shift+R";
        if (replaceShortcut && replaceShortcut !== translateShortcut) {
          console.log("🔌 [Plugin] Registering REPLACE:", replaceShortcut);
          const replaceSuccess = await registerHotkey(replaceShortcut);
          
          if (replaceSuccess) {
            console.log("✅ [Plugin] Replace hotkey registered");
          } else {
            console.error("❌ [Plugin] Failed to register replace hotkey");
          }
        }
        
        console.log("🎉 [Plugin] === PLUGIN HOTKEYS READY ===");
      }
    };

    initializeHotkeys();
    
    // Cleanup on unmount ONLY (not on settings change)
    return () => {
      console.log("🧹 [Workflow] Component unmounting - cleanup hotkeys");
      if (useWin32) {
        console.log("🧹 [Win32] Stopping Win32 manager");
        stopWin32Hotkeys();
      } else {
        console.log("🧹 [Plugin] Unregistering plugin hotkeys");
        unregisterHotkey();
      }
      // DON'T reset isInitialized here - let useEffect logic handle re-init
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [
    settings?.use_win32_hotkeys,
    settings?.translate_shortcut, 
    settings?.replace_shortcut,
    settings?.win32_translate_shortcut,
    settings?.win32_replace_shortcut
  ]); // Re-run if hotkeys change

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
    const useWin32 = settings.use_win32_hotkeys && isWindows;

    // Normalize shortcut format for comparison (Plugin mode only)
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
      console.log(`🎧 [Workflow] Mode: ${useWin32 ? '🪟 WIN32' : '🔌 PLUGIN'}`);
      debugLog("Workflow", "Setting up hotkey listener", { mode: useWin32 ? 'Win32' : 'Plugin' });
      
      if (useWin32) {
        // ===== WIN32 LISTENER =====
        console.log("🪟 [Win32] Listening for Win32 hotkey events...");
        
        unlistenPromise = listenForWin32Hotkey(async (name) => {
          console.log("🔥 [Win32] ═══ HOTKEY PRESSED ═══");
          console.log("🔥 [Win32] Name:", name);
          debugLog("Workflow", "🔥 Win32 hotkey triggered!", name);
          
          // Win32 events come with name ("translate" or "replace")
          if (name === "replace") {
            console.log("🔄 [Win32] ✅ REPLACE - Triggering workflow");
            await handleReplaceHotkey();
          } else if (name === "translate") {
            console.log("🌐 [Win32] ✅ TRANSLATE - Triggering workflow");
            await handleTranslateHotkey();
          } else {
            console.log("⚠️  [Win32] ❌ UNKNOWN name:", name);
          }
        });
        
        console.log("✅ [Win32] Listener ready");
      } else {
        // ===== PLUGIN LISTENER =====
        console.log("🔌 [Plugin] Listening for plugin hotkey events...");
        
        const normalizedTranslate = normalizeShortcut(settings.translate_shortcut);
        const normalizedReplace = normalizeShortcut(settings.replace_shortcut);
        console.log("🔑 [Plugin] Normalized shortcuts:", {
          translate: { original: settings.translate_shortcut, normalized: normalizedTranslate },
          replace: { original: settings.replace_shortcut, normalized: normalizedReplace }
        });
        
        unlistenPromise = listenForHotkey(async (shortcut) => {
          console.log("🔥 [Plugin] ═══ HOTKEY EVENT RECEIVED ═══");
          console.log("🔥 [Plugin] Received:", shortcut);
          debugLog("Workflow", "🔥 Plugin hotkey triggered!", shortcut);
          
          const normalizedReceived = normalizeShortcut(shortcut);
          console.log("🔍 [Plugin] Comparing:", {
            received: shortcut,
            normalized: normalizedReceived,
            translate: normalizedTranslate,
            replace: normalizedReplace,
            matchTranslate: normalizedReceived === normalizedTranslate,
            matchReplace: normalizedReceived === normalizedReplace
          });
          
          // Determine which workflow to trigger based on normalized shortcut
          if (normalizedReceived === normalizedReplace) {
            console.log("🔄 [Plugin] ✅ MATCH REPLACE - Triggering workflow");
            await handleReplaceHotkey();
          } else if (normalizedReceived === normalizedTranslate) {
            console.log("🌐 [Plugin] ✅ MATCH TRANSLATE - Triggering workflow");
            await handleTranslateHotkey();
          } else {
            console.log("⚠️  [Plugin] ❌ NO MATCH - Unknown hotkey:", shortcut);
          }
        });
        
        console.log("✅ [Plugin] Listener ready");
      }
      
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
  }, [
    settings?.use_win32_hotkeys,
    settings?.translate_shortcut, 
    settings?.replace_shortcut
  ]); // Re-run when mode or shortcuts change

  // This component doesn't render anything
  return null;
}
