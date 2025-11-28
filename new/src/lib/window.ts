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
    
    // Check if popup is currently visible
    const isVisible = await popup.isVisible();
    logger.debug("Popup visibility", { isVisible });
    
    // If popup is already visible, hide it first to clear old content
    if (isVisible) {
      logger.debug("Popup already visible, hiding first");
      await popup.hide();
      // Wait for hide event to trigger reset
      await new Promise(resolve => setTimeout(resolve, TIMING.POPUP_RESET_DELAY));
      logger.debug("Hide reset complete");
    }
    
    // Show popup first (initially hidden with opacity: 0)
    logger.debug("Showing popup window");
    await popup.show();
    
    // Wait for popup ready signal (or timeout)
    logger.debug("Waiting for popup-ready signal");
    await waitForPopupReady(popup);
    
    // NOW emit result (popup is ready to receive)
    logger.debug("Emitting translation result to ready popup");
    const emitSuccess = await safeEmit(popup, "translation-result", result);
    
    if (!emitSuccess) {
      logger.error("Failed to emit translation result, popup may not display correctly");
      // Continue anyway - popup might still work
    }
    
    await popup.setFocus();
    
    endTimer();
    logger.info("Popup opened successfully");
    
    return popup;
  } catch (error) {
    logger.error("Failed to open popup window", error);
    throw error;
  }
}
