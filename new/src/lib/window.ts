import { WebviewWindow } from "@tauri-apps/api/webviewWindow";
import { TranslationResult } from "@/types/translation";

export async function openPopupWindow(result: TranslationResult) {
  try {
    console.log("[Window] Opening popup window...");
    
    // Get popup window (pre-defined in tauri.conf.json)
    const popup = await WebviewWindow.getByLabel("popup");
    
    if (!popup) {
      console.error("[Window] ✗ Popup window not found!");
      return;
    }
    
    console.log("[Window] Popup window exists, emitting result...");
    
    // Emit result
    await popup.emit("translation-result", result);
    console.log("[Window] ✓ Result emitted to popup");
    
    // Wait a bit for popup to process the event
    await new Promise(resolve => setTimeout(resolve, 50));
    
    // Show and focus
    await popup.show();
    await popup.setFocus();
    console.log("[Window] ✓ Window shown");
    
    return popup;
  } catch (error) {
    console.error("[Window] ✗ Failed to open popup window:", error);
    throw error;
  }
}
