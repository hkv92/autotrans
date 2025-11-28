/**
 * useTranslationListener - Listens for translation results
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
  const currentWindow = getCurrentWebviewWindow();
  
  useEffect(() => {
    logger.debug("Setting up translation-result listener");
    
    // Listen for translation results
    const unlistenTranslation = listen<TranslationResult>("translation-result", (event) => {
      eventCounterRef.current++;
      const endTimer = logger.time(`Translation result #${eventCounterRef.current}`);
      
      logger.group("Translation Result", () => {
        logger.debug("Payload received", {
          text: event.payload.translated_text?.substring(0, 50),
          from: event.payload.source_language,
          to: event.payload.target_language,
        });
      });
      
      // Validate payload
      if (!event.payload || !event.payload.translated_text) {
        logger.error("Invalid payload structure", event.payload);
        return;
      }
      
      // Skip duplicates
      if (event.payload.translated_text === lastTextRef.current) {
        logger.warn("Duplicate result detected, skipping");
        return;
      }
      
      // Update state
      lastTextRef.current = event.payload.translated_text;
      setResult(event.payload);
      setIsVisible(true);
      
      logger.info("Translation updated and visible");
      endTimer();
    });
    
    // Listen for window hide events
    const unlistenHide = listen("tauri://window-hide", () => {
      logger.debug("Window hidden, resetting state");
      
      // Reset state
      setResult(null);
      setIsVisible(false);
      lastTextRef.current = "";
      
      logger.debug("Reset complete");
    });
    
    // Listen for window show events - emit ready signal
    const unlistenShow = listen("tauri://window-show", async () => {
      logger.debug("Window shown, emitting popup-ready signal");
      await currentWindow.emit("popup-ready");
      logger.debug("Popup ready signal sent");
    });
    
    logger.info("Translation listener setup complete");
    
    // Emit initial ready signal
    logger.debug("Emitting initial popup-ready signal");
    currentWindow.emit("popup-ready");
    logger.info("Popup ready to receive translation events");
    
    // Cleanup
    return () => {
      unlistenTranslation.then((fn) => fn());
      unlistenHide.then((fn) => fn());
      unlistenShow.then((fn) => fn());
    };
  }, [currentWindow]);
  
  return { result, isVisible };
}
