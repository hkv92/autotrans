import { WebviewWindow } from "@tauri-apps/api/webviewWindow";
import { TranslationResult } from "@/types/translation";
import { logger } from "./logger";
import { TIMING } from "./constants";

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
    
    // EMIT RESULT FIRST (while popup is hidden!)
    logger.debug("Emitting result to hidden popup");
    await popup.emit("translation-result", result);
    
    // Small delay for popup to process event
    await new Promise(resolve => setTimeout(resolve, TIMING.POPUP_INIT_DELAY));
    
    // NOW show popup (already has result!)
    logger.debug("Showing popup with result");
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
