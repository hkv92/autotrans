/**
 * useAutoCloseTimer - Manages popup auto-close timer with pause/resume
 */

import { useEffect, useRef, useState } from "react";
import { getCurrentWebviewWindow } from "@tauri-apps/api/webviewWindow";
import { logger } from "../../src/lib/logger";

interface TranslationResult {
  translated_text: string;
  source_language: string;
  target_language: string;
  duration_ms: number;
}

export function useAutoCloseTimer(
  result: TranslationResult | null,
  seconds: number
) {
  const [isPaused, setIsPaused] = useState(false);
  const timerRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const currentWindow = getCurrentWebviewWindow();
  
  // Clear timer helper
  const clearTimer = () => {
    if (timerRef.current) {
      clearTimeout(timerRef.current);
      timerRef.current = null;
      logger.debug("Auto-close timer cleared");
    }
  };
  
  // Main timer effect
  useEffect(() => {
    // Clear existing timer
    clearTimer();
    
    // Don't start if no result, disabled, or paused
    if (!result || seconds === 0 || isPaused) {
      if (seconds === 0) {
        logger.debug("Auto-close disabled (0 seconds)");
      }
      return;
    }
    
    // Start timer
    logger.group("Timer: Starting", () => {
      logger.debug("Auto-close timer", { seconds });
    });
    
    timerRef.current = setTimeout(() => {
      logger.debug("Timer expired, hiding popup");
      currentWindow.hide();
    }, seconds * 1000);
    
    // Cleanup
    return clearTimer;
  }, [result, seconds, isPaused, currentWindow]);
  
  // Pause/Resume functions
  const pause = () => {
    logger.debug("Timer paused (mouse hover)");
    setIsPaused(true);
  };
  
  const resume = () => {
    logger.debug("Timer resumed (mouse leave)");
    setIsPaused(false);
  };
  
  return { isPaused, pause, resume };
}
