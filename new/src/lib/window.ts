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
    // Don't trust isVisible() - always hide to ensure clean state
    const timestamp1 = Date.now();
    logger.debug(`[TIMING ${timestamp1}] Force hiding popup to reset state`);
    console.log(`🔄 [MAIN-TIMING ${timestamp1}] FORCE HIDE popup`);
    
    await popup.hide();
    const timestamp2 = Date.now();
    logger.debug(`[TIMING ${timestamp2}] Hide called, waiting ${TIMING.POPUP_RESET_DELAY}ms for reset`);
    console.log(`⏳ [MAIN-TIMING ${timestamp2}] Wait ${TIMING.POPUP_RESET_DELAY}ms for state reset`);
    
    // Wait for hide event to trigger state reset in popup
    await new Promise(resolve => setTimeout(resolve, TIMING.POPUP_RESET_DELAY));
    const timestamp3 = Date.now();
    logger.debug(`[TIMING ${timestamp3}] Reset complete (took ${timestamp3 - timestamp2}ms)`);
    console.log(`✅ [MAIN-TIMING ${timestamp3}] State should be reset now`);
    
    // ✅ CRITICAL FIX: Emit data FIRST while popup is hidden
    // This prevents showing old/blank content before new data arrives
    const timestamp4 = Date.now();
    logger.debug(`[TIMING ${timestamp4}] Emitting translation result to HIDDEN popup`);
    console.log(`🚀 [MAIN-TIMING ${timestamp4}] Emit data BEFORE show`);
    const emitSuccess = await safeEmit(popup, "translation-result", result);
    const timestamp5 = Date.now();
    logger.debug(`[TIMING ${timestamp5}] Emit completed (took ${timestamp5 - timestamp4}ms)`);
    
    if (!emitSuccess) {
      logger.error("Failed to emit translation result, popup may not display correctly");
      // Continue anyway - popup might still work
    }
    
    // Small delay for event processing (50ms)
    await new Promise(resolve => setTimeout(resolve, 50));
    const timestamp6 = Date.now();
    logger.debug(`[TIMING ${timestamp6}] Event processing delay complete`);
    
    // NOW show popup (already has new data!)
    const timestamp7 = Date.now();
    logger.debug(`[TIMING ${timestamp7}] Showing popup window WITH DATA`);
    console.log(`🚀 [MAIN-TIMING ${timestamp7}] Show popup (data already sent)`);
    await popup.show();
    const timestamp8 = Date.now();
    logger.debug(`[TIMING ${timestamp8}] Show completed (took ${timestamp8 - timestamp7}ms)`);
    
    await popup.setFocus();
    
    endTimer();
    logger.info("Popup opened successfully");
    
    return popup;
  } catch (error) {
    logger.error("Failed to open popup window", error);
    throw error;
  }
}
