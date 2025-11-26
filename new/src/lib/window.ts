import { WebviewWindow } from "@tauri-apps/api/webviewWindow";
import { TranslationResult } from "@/types/translation";

export async function openPopupWindow(result: TranslationResult) {
  try {
    console.log("[Window] Opening popup window...");
    
    // Try to get existing window first
    const existingWindow = await WebviewWindow.getByLabel("popup");
    
    if (existingWindow) {
      console.log("[Window] Popup window already exists, focusing...");
      
      // Emit BEFORE show to ensure listener is ready
      console.log("[Window] Emitting result to existing window...");
      await existingWindow.emit("translation-result", result);
      console.log("[Window] ✓ Result emitted to existing window");
      
      // Then show and focus
      await existingWindow.show();
      await existingWindow.setFocus();
      
      return existingWindow;
    }

    // Create new popup window (hidden initially to avoid flash)
    console.log("[Window] Creating new popup window...");
    const popup = new WebviewWindow("popup", {
      url: "popup.html",
      title: "AutoTrans",
      width: 500,
      height: 400,
      resizable: true,
      center: true,
      alwaysOnTop: false,
      skipTaskbar: false,
      visible: false,  // Start hidden to avoid flash
    });

    // Wait for window to be ready
    await new Promise((resolve) => {
      popup.once("tauri://created", () => {
        console.log("[Window] ✓ Popup window created successfully");
        resolve(true);
      });
    });

    // Wait longer for React to mount and listener to be ready
    // Increased delay to ensure listener is 100% ready (avoid race condition)
    console.log("[Window] Waiting for React to mount and listener setup...");
    await new Promise(resolve => setTimeout(resolve, 300));
    
    console.log("[Window] Emitting result to new window...");
    await popup.emit("translation-result", result);
    console.log("[Window] ✓ Result emitted successfully");

    // Show window after result is sent (avoid flash)
    await new Promise(resolve => setTimeout(resolve, 50));
    await popup.show();
    console.log("[Window] ✓ Window shown");

    return popup;
  } catch (error) {
    console.error("[Window] ✗ Failed to open popup window:", error);
    throw error;
  }
}

export async function closePopupWindow() {
  try {
    const popup = await WebviewWindow.getByLabel("popup");
    if (popup) {
      await popup.close();
      console.log("[Window] Popup closed");
    }
  } catch (error) {
    console.error("Failed to close popup window:", error);
  }
}

export async function togglePopupAlwaysOnTop(alwaysOnTop: boolean) {
  try {
    const popup = await WebviewWindow.getByLabel("popup");
    if (popup) {
      await popup.setAlwaysOnTop(alwaysOnTop);
      console.log("[Window] Always on top:", alwaysOnTop);
    }
  } catch (error) {
    console.error("Failed to toggle always on top:", error);
  }
}
