/**
 * useTranslationListener - Listens for translation results
 * 
 * KEY BEHAVIORS:
 * - Listens for 'translation-result' events from main window
 * - Automatically resets state when window hides (tauri://window-hide)
 * - Prevents duplicate results (compares with lastTextRef)
 * - Emits 'popup-ready' signal on mount and window show
 * 
 * STATE RESET ON HIDE:
 * - result → null
 * - isVisible → false
 * - lastTextRef → ""
 */

import { useState, useEffect, useRef } from "react";
import { getCurrentWebviewWindow } from "@tauri-apps/api/webviewWindow";
import { listen } from "@tauri-apps/api/event";
import { logger } from "../../src/lib/logger";

interface TranslationResult {
  translated_text: string;
  source_language: string;
  target_language: string;
  duration_ms: number;
}

export function useTranslationListener() {
  const [result, setResult] = useState<TranslationResult | null>(null);
  const [isVisible, setIsVisible] = useState(false);
  const lastTextRef = useRef<string>("");
  const eventCounterRef = useRef(0);
  // Pin window instance — getCurrentWebviewWindow() returns NEW instance per call.
  const currentWindowRef = useRef(getCurrentWebviewWindow());
  
  useEffect(() => {
    const mountTimestamp = Date.now();
    console.log(`🎣 [POPUP-TIMING ${mountTimestamp}] useTranslationListener MOUNTED`);
    logger.debug("Setting up translation-result listener");
    
    // Listen for translation results
    const unlistenTranslation = listen<TranslationResult>("translation-result", (event) => {
      eventCounterRef.current++;
      const timestamp = Date.now();
      const endTimer = logger.time(`Translation result #${eventCounterRef.current}`);
      
      logger.group("Translation Result", () => {
        logger.debug(`[POPUP-TIMING ${timestamp}] Payload received`, {
          text: event.payload.translated_text?.substring(0, 50),
          from: event.payload.source_language,
          to: event.payload.target_language,
          currentResultText: result?.translated_text?.substring(0, 50),
          lastTextRef: lastTextRef.current?.substring(0, 50)
        });
      });
      
      // Validate payload
      if (!event.payload || !event.payload.translated_text) {
        logger.error("Invalid payload structure", event.payload);
        return;
      }
      
      // Skip duplicates
      if (event.payload.translated_text === lastTextRef.current) {
        logger.warn(`[POPUP-TIMING ${Date.now()}] Duplicate result detected, skipping`);
        return;
      }
      
      // Update state
      const timestamp2 = Date.now();
      logger.debug(`[POPUP-TIMING ${timestamp2}] Updating state: result + isVisible=true`);
      lastTextRef.current = event.payload.translated_text;
      setResult(event.payload);
      setIsVisible(true);
      
      const timestamp3 = Date.now();
      logger.info(`[POPUP-TIMING ${timestamp3}] Translation updated and visible (setState took ${timestamp3 - timestamp2}ms)`);
      endTimer();
    });
    
    // Listen for window hide events
    const unlistenHide = listen("tauri://window-hide", () => {
      const timestamp = Date.now();
      logger.debug(`[POPUP-TIMING ${timestamp}] Window hidden, resetting state`);
      logger.debug(`[POPUP-TIMING ${timestamp}] BEFORE reset - result:`, result?.translated_text?.substring(0, 50));
      
      // Reset state
      setResult(null);
      setIsVisible(false);
      lastTextRef.current = "";
      
      const timestamp2 = Date.now();
      logger.debug(`[POPUP-TIMING ${timestamp2}] Reset complete (took ${timestamp2 - timestamp}ms)`);
    });
    
    // Listen for window show events - emit ready signal
    const unlistenShow = listen("tauri://window-show", async () => {
      const timestamp = Date.now();
      logger.debug(`[POPUP-TIMING ${timestamp}] Window shown, emitting popup-ready signal`);
      logger.debug(`[POPUP-TIMING ${timestamp}] CURRENT state - result:`, result?.translated_text?.substring(0, 50), "isVisible:", isVisible);
      await currentWindowRef.current.emit("popup-ready");
      const timestamp2 = Date.now();
      logger.debug(`[POPUP-TIMING ${timestamp2}] Popup ready signal sent (took ${timestamp2 - timestamp}ms)`);
    });
    
    logger.info("Translation listener setup complete");
    
    // Emit initial ready signal
    const readyTimestamp = Date.now();
    console.log(`🚀 [POPUP-TIMING ${readyTimestamp}] Emitting INITIAL popup-ready signal`);
    logger.debug("Emitting initial popup-ready signal");
    currentWindowRef.current.emit("popup-ready");
    const readyTimestamp2 = Date.now();
    console.log(`🚀 [POPUP-TIMING ${readyTimestamp2}] Initial popup-ready emitted (took ${readyTimestamp2 - readyTimestamp}ms)`);
    logger.info("Popup ready to receive translation events");
    
    // Cleanup
    return () => {
      unlistenTranslation.then((fn) => fn());
      unlistenHide.then((fn) => fn());
      unlistenShow.then((fn) => fn());
    };
  }, []);
  
  return { result, isVisible };
}
