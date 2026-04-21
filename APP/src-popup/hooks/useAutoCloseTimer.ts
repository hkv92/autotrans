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
  // IMPORTANT: getCurrentWebviewWindow() returns a NEW WebviewWindow
  // instance on every call. Capture once into a ref so it does NOT
  // appear in deps and reset the timer on every re-render.
  const currentWindowRef = useRef(getCurrentWebviewWindow());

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

    const startedAt = Date.now();
    timerRef.current = setTimeout(() => {
      const actual = Date.now() - startedAt;
      logger.debug("Timer expired, hiding popup", { plannedMs: seconds * 1000, actualMs: actual });
      currentWindowRef.current.hide();
    }, seconds * 1000);

    // Cleanup
    return clearTimer;
  }, [result, seconds, isPaused]);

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
