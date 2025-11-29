import { WebviewWindow } from "@tauri-apps/api/webviewWindow";
import { TranslationResult } from "@/types/translation";
import { logger } from "./logger";
import { TIMING, POPUP } from "./constants";
import { safeEmit } from "./error-handler";

/**
 * Opens popup window with translation result
 * Flow: Hide → Reset → Emit data → Show
 */
export async function openPopupWindow(result: TranslationResult) {
  try {
    // Get popup window (already created in tauri.conf.json)
    const popup = await WebviewWindow.getByLabel("popup");
    
    if (!popup) {
      throw new Error("Popup window not found");
    }
    
    // Hide first to reset state
    await popup.hide();
    await new Promise(resolve => setTimeout(resolve, TIMING.POPUP_RESET_DELAY));
    
    // Emit data while hidden
    const emitSuccess = await safeEmit(popup, "translation-result", result);
    if (!emitSuccess) {
      logger.error("Failed to emit translation result");
    }
    
    // Wait for data processing
    await new Promise(resolve => setTimeout(resolve, 50));
    
    // Show popup with new data
    await popup.show();
    await popup.setFocus();
    
    return popup;
  } catch (error) {
    logger.error("Failed to open popup", error);
    throw error;
  }
}
