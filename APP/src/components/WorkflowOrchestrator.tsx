import { useEffect, useRef, useCallback } from "react";
import { useSettings } from "@/contexts/SettingsContext";
import { useHotkey, type HotkeyEvent } from "@/hooks/useHotkey";
import { useClipboard } from "@/hooks/useClipboard";
import { useTranslation } from "@/hooks/useTranslation";
import { openPopupWindow } from "@/lib/window";
import { debugLog, debugError } from "@/lib/debug";
import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";
import type { VoiceEvent } from "@/types/voice";

/**
 * WorkflowOrchestrator - Manages the full translation workflow
 * Uses plugin-based hotkey system (cross-platform)
 * 
 * Three workflows:
 * 1. Transcribe: Hotkey Press → Toggle voice recording
 * 2. Translate: Hotkey Press → Get Clipboard → Translate → Show Popup
 * 3. Replace: Hotkey Press → Get Clipboard → Translate → Set Clipboard → Paste → Show Popup
 */
export function WorkflowOrchestrator() {
  const { settings } = useSettings();
  const { registerHotkey, unregisterHotkey, listenForHotkey } = useHotkey();
  const { getClipboardText, setClipboardText } = useClipboard();
  const { translateSmart } = useTranslation();
  const isInitialized = useRef(false);

  console.log("🔷 WorkflowOrchestrator mounted/re-rendered");

  // Add refs to prevent duplicate workflow execution
  const isTranslating = useRef(false);
  const isReplacing = useRef(false);

  // Voice recording state ref
  const voiceActiveRef = useRef(false);

  // Debounce ref for key repeat prevention (30ms like Handy)
  const lastVoicePressTime = useRef(0);

  // Listen for voice events to track state
  useEffect(() => {
    const unlistenPromise = listen<VoiceEvent>("voice-event", (event) => {
      const p = event.payload;
      if (p.type === "StateChanged") {
        voiceActiveRef.current = p.state === "connecting" || p.state === "recording" || p.state === "processing";
      } else if (p.type === "Finished" || p.type === "Error") {
        voiceActiveRef.current = false;
      }
    });
    return () => { unlistenPromise.then(fn => fn()); };
  }, []);

  // Handle voice recording with push-to-talk vs toggle modes (like Handy)
  // - Push-to-talk (push_to_talk=true): Press=start, Release=stop
  // - Toggle (push_to_talk=false): Press=toggle, Release=ignore
  const handleVoiceEvent = useCallback(async (is_pressed: boolean) => {
    const isPushToTalk = settings?.voice?.push_to_talk ?? false;
    
    // Key repeat prevention: 30ms debounce for press events (like Handy)
    if (is_pressed) {
      const now = Date.now();
      const timeSinceLastPress = now - lastVoicePressTime.current;
      if (timeSinceLastPress < 30) {
        console.log("🎤 [Voice] Debounced press event (key repeat prevention)", { timeSinceLastPress });
        return;
      }
      lastVoicePressTime.current = now;
    }
    
    if (isPushToTalk) {
      // PUSH-TO-TALK MODE: Press=start, Release=stop
      if (is_pressed && !voiceActiveRef.current) {
        console.log("🎤 [Voice] Push-to-talk: Starting recording (key pressed)");
        try { await invoke("start_voice_recording"); } catch (e) { console.error("🎤 [Voice] Start failed:", e); }
      } else if (!is_pressed && voiceActiveRef.current) {
        console.log("🎤 [Voice] Push-to-talk: Stopping recording (key released)");
        try { await invoke("stop_voice_recording"); } catch (e) { console.error("🎤 [Voice] Stop failed:", e); }
      }
    } else {
      // TOGGLE MODE: Press=toggle, Release=ignore
      if (!is_pressed) {
        console.log("🎤 [Voice] Toggle mode: Ignoring release event");
        return;
      }
      
      if (voiceActiveRef.current) {
        console.log("🎤 [Voice] Toggle mode: Stopping recording (press while active)");
        try { await invoke("stop_voice_recording"); } catch (e) { console.error("🎤 [Voice] Stop failed:", e); }
      } else {
        console.log("🎤 [Voice] Toggle mode: Starting recording (press while idle)");
        try { await invoke("start_voice_recording"); } catch (e) { console.error("🎤 [Voice] Start failed:", e); }
      }
    }
  }, [settings?.voice?.push_to_talk]);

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
      bindings: settings?.bindings
    });
    
    if (!settings) {
      console.log("⏭️  [Workflow] No settings yet, waiting...");
      return;
    }

    const isFirstInit = !isInitialized.current;
    
    const initializeHotkeys = async () => {
      if (isFirstInit) {
        console.log("🎹 [Workflow] === FIRST INITIALIZATION ===");
      } else {
        console.log("🔄 [Workflow] === RE-REGISTERING HOTKEYS (Settings Changed) ===");
      }
      
      console.log("🔌 [Plugin] Using plugin hotkey mode");
      debugLog("Workflow", isFirstInit ? "First init" : "Re-registering hotkeys", { mode: 'Plugin' });
      
      // Mark as initialized
      isInitialized.current = true;
      
      // ===== PLUGIN MODE =====
      console.log("🔌 [Plugin] Unregistering old hotkeys...");
      await unregisterHotkey();
      
      // Use new bindings system
      const pluginBindings = settings.bindings || {};
      const transcribePluginBinding = pluginBindings["transcribe"];
      const translatePluginBinding = pluginBindings["translate"];
      const replacePluginBinding = pluginBindings["replace"];
      
      // Register transcribe hotkey
      const transcribeShortcut = transcribePluginBinding?.current_binding || "Ctrl+Space";
      console.log("🔌 [Plugin] Registering TRANSCRIBE:", transcribeShortcut);
      const transcribeSuccess = await registerHotkey(transcribeShortcut);
      if (transcribeSuccess) {
        console.log("✅ [Plugin] Transcribe hotkey registered");
      } else {
        console.error("❌ [Plugin] Failed to register transcribe hotkey");
      }
      
      // Register translate hotkey
      const translateShortcut = translatePluginBinding?.current_binding || settings.translate_shortcut || "Ctrl+Shift+T";
      console.log("🔌 [Plugin] Registering TRANSLATE:", translateShortcut);
      const translateSuccess = await registerHotkey(translateShortcut);
      
      if (translateSuccess) {
        console.log("✅ [Plugin] Translate hotkey registered");
      } else {
        console.error("❌ [Plugin] Failed to register translate hotkey");
      }
      
      // Register replace hotkey (if different from translate)
      const replaceShortcut = replacePluginBinding?.current_binding || settings.replace_shortcut || "Ctrl+Shift+R";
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
    };

    initializeHotkeys();
    
    // Cleanup on unmount ONLY (not on settings change)
    return () => {
      console.log("🧹 [Workflow] Component unmounting - cleanup hotkeys");
      console.log("🧹 [Plugin] Unregistering plugin hotkeys");
      unregisterHotkey();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [
    settings?.translate_shortcut, 
    settings?.replace_shortcut,
    settings?.bindings,
    registerHotkey,
    unregisterHotkey
  ]); // Re-run if hotkeys change

  // Listen for hotkey events and trigger appropriate workflow
  // Reset listener when bindings change so we use fresh shortcut values
  const listenerSetup = useRef(false);
  const prevBindingsRef = useRef<string>('');
  
  useEffect(() => {
    console.log("👂 [Workflow] Listener effect running", { 
      hasSettings: !!settings,
      listenerSetup: listenerSetup.current,
      bindings: settings?.bindings
    });
    
    // Check if bindings changed - if so, reset listener to use fresh shortcut values
    const currentBindingsStr = JSON.stringify(settings?.bindings || {});
    if (listenerSetup.current && prevBindingsRef.current !== currentBindingsStr) {
      console.log("🔄 [Workflow] Bindings changed, resetting listener");
      listenerSetup.current = false;
      prevBindingsRef.current = currentBindingsStr;
    }
    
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
    const normalizeShortcut = (shortcut: string): string => {
      return shortcut
        .toLowerCase()
        .replace(/commandorcontrol/g, 'ctrl')
        .replace(/control/g, 'ctrl')
        .replace(/\s+/g, '') // Remove spaces
        .split('+')
        .map(k => k.trim())
        .sort()
        .join('+');
    };

    const setupListener = async () => {
      console.log("🎧 [Workflow] === SETTING UP HOTKEY LISTENER ===");
      console.log("🔌 [Plugin] Using plugin hotkey mode");
      debugLog("Workflow", "Setting up hotkey listener", { mode: 'Plugin' });
      
      // ===== PLUGIN LISTENER =====
      console.log("🔌 [Plugin] Listening for plugin hotkey events...");
      
      // Use bindings for comparison
      const bindings = settings.bindings || {};
      const transcribeBinding = bindings["transcribe"];
      const translateBinding = bindings["translate"];
      const replaceBinding = bindings["replace"];
      
      const transcribeShortcut = transcribeBinding?.current_binding || "Ctrl+Space";
      const translateShortcut = translateBinding?.current_binding || settings.translate_shortcut || "Ctrl+Shift+T";
      const replaceShortcut = replaceBinding?.current_binding || settings.replace_shortcut || "Ctrl+Shift+R";
      
      const normalizedTranscribe = normalizeShortcut(transcribeShortcut);
      const normalizedTranslate = normalizeShortcut(translateShortcut);
      const normalizedReplace = normalizeShortcut(replaceShortcut);
      
      console.log("🔑 [Plugin] Shortcuts from bindings:", {
        transcribe: transcribeShortcut,
        translate: translateShortcut,
        replace: replaceShortcut
      });
      
      unlistenPromise = listenForHotkey(async (event: HotkeyEvent) => {
        console.log("🔥 [Plugin] ═══ HOTKEY EVENT RECEIVED ═══");
        console.log("🔥 [Plugin] Received:", event);
        debugLog("Workflow", "🔥 Plugin hotkey triggered!", event);
        
        const { shortcut, is_pressed } = event;
        const normalizedReceived = normalizeShortcut(shortcut);
        
        console.log("🔍 [Plugin] Comparing:", {
          received: shortcut,
          is_pressed,
          normalized: normalizedReceived,
          transcribe: normalizedTranscribe,
          translate: normalizedTranslate,
          replace: normalizedReplace,
          matchTranscribe: normalizedReceived === normalizedTranscribe,
          matchTranslate: normalizedReceived === normalizedTranslate,
          matchReplace: normalizedReceived === normalizedReplace
        });
        
        // Determine which workflow to trigger based on normalized shortcut
        if (normalizedReceived === normalizedReplace) {
          // Replace workflow: only trigger on press
          if (is_pressed) {
            console.log("🔄 [Plugin] ✅ MATCH REPLACE - Triggering workflow");
            await handleReplaceHotkey();
          }
        } else if (normalizedReceived === normalizedTranslate) {
          // Translate workflow: only trigger on press
          if (is_pressed) {
            console.log("🌐 [Plugin] ✅ MATCH TRANSLATE - Triggering workflow");
            await handleTranslateHotkey();
          }
        } else if (normalizedReceived === normalizedTranscribe) {
          // Voice recording: handle both press and release based on mode
          console.log("🎤 [Plugin] ✅ MATCH TRANSCRIBE - Triggering voice recording");
          await handleVoiceEvent(is_pressed);
        } else {
          console.log("⚠️  [Plugin] ❌ NO MATCH - Unknown hotkey:", shortcut);
        }
      });
      
      console.log("✅ [Plugin] Listener ready");
      
      listenerSetup.current = true;
      prevBindingsRef.current = JSON.stringify(settings?.bindings || {});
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
    settings?.translate_shortcut, 
    settings?.replace_shortcut,
    settings?.bindings
  ]); // Re-run when shortcuts change

  // This component doesn't render anything
  return null;
}
