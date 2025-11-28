import { WebviewWindow } from "@tauri-apps/api/webviewWindow";
import { listen } from "@tauri-apps/api/event";
import { TranslationResult } from "@/types/translation";
import { logger } from "./logger";
import { TIMING } from "./constants";
import { safeEmit } from "./error-handler";

/**
 * Wait for popup to emit 'popup-ready' event
 * Falls back to timeout if event not received
 */
async function waitForPopupReady(_popup: WebviewWindow): Promise<void> {
  return new Promise((resolve) => {
    let resolved = false;
    const cleanup = () => {
      resolved = true;
    };
    
    // Listen for popup-ready event
    const unlistenPromise = listen('popup-ready', () => {
      if (resolved) return;
      logger.debug('Popup ready signal received');
      cleanup();
      unlistenPromise.then(fn => fn());
      resolve();
    });
    
    // Timeout fallback
    setTimeout(() => {
      if (resolved) return;
      logger.warn('Popup ready timeout, proceeding anyway');
      cleanup();
      unlistenPromise.then(fn => fn());
      resolve();
    }, TIMING.POPUP_READY_TIMEOUT);
  });
}

/**
 * Opens popup window with translation result
 * 
 * CRITICAL FLOW (to prevent showing old data):
 * 1. Force hide popup → triggers state reset in popup
 * 2. Wait 50ms → ensure reset complete
 * 3. Emit translation data → popup receives while hidden
 * 4. Wait 50ms → ensure data processed
 * 5. Show popup → user sees NEW data immediately!
 * 
 * Total time: ~100-150ms (vs old approach: 3000ms timeout)
 */
export async function openPopupWindow(result: TranslationResult) {
  const endTimer = logger.time("Open popup window");
  
  try {
    logger.group("Window: Opening Popup", () => {
      logger.debug("Translation result", {
        text: result.translated_text.substring(0, 50) + "...",
        from: result.source_language,
        to: result.target_language,
        duration: result.duration_ms
      });
    });
    
    // Get popup window (pre-defined in tauri.conf.json)
    logger.debug("Getting popup by label 'popup'");
    const popup = await WebviewWindow.getByLabel("popup");
    
    if (!popup) {
      logger.error("Popup window not found!");
      return;
    }
    
    logger.debug("Popup window found");
    
    // ✅ CRITICAL FIX: ALWAYS hide popup first to force state reset
    logger.debug("Force hiding popup to reset state");
    await popup.hide();
    
    // Wait for hide event to trigger state reset in popup
    await new Promise(resolve => setTimeout(resolve, TIMING.POPUP_RESET_DELAY));
    logger.debug("State reset complete");
    
    // ✅ CRITICAL FIX: Emit data FIRST while popup is hidden
    // This prevents showing old/blank content before new data arrives
    logger.debug("Emitting translation result to hidden popup");
    const emitSuccess = await safeEmit(popup, "translation-result", result);
    
    if (!emitSuccess) {
      logger.error("Failed to emit translation result");
    }
    
    // Small delay for event processing (50ms)
    await new Promise(resolve => setTimeout(resolve, 50));
    logger.debug("Event processing complete");
    
    // NOW show popup (already has new data!)
    logger.debug("Showing popup window with data");
    await popup.show();
    
    await popup.setFocus();
    
    endTimer();
    logger.info("Popup opened successfully");
    
    return popup;
  } catch (error) {
    logger.error("Failed to open popup window", error);
    throw error;
  }
}
