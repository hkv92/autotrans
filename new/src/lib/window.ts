import { WebviewWindow } from "@tauri-apps/api/webviewWindow";
import { TranslationResult } from "@/types/translation";

// Preload popup window on app startup to avoid delay
export async function preloadPopupWindow() {
  try {
    console.log("[Window] Preloading popup window...");
    const existing = await WebviewWindow.getByLabel("popup");
    if (existing) {
      console.log("[Window] Popup already exists");
      return;
    }

    const popup = new WebviewWindow("popup", {
      url: "/popup",  // Use built popup route (Vite build artifact)
      title: "AutoTrans",
      width: 500,
      height: 400,
      resizable: true,
      center: true,
      alwaysOnTop: false,
      skipTaskbar: false,
      visible: false,  // Hidden until "popup-ready"
      decorations: false,  // No native titlebar - use custom!
      transparent: false,
    });

    await new Promise((resolve) => {
      popup.once("tauri://created", () => {
        console.log("[Window] ✓ Popup preloaded successfully");
        resolve(true);
      });
    });

    // Wait for popup to emit "popup-ready" before considering it ready
    await new Promise<void>((resolve) => {
      const unlisten = popup.listen("popup-ready", () => {
        console.log("[Window] ✓ Popup is ready (React rendered)");
        unlisten.then(fn => fn());
        resolve();
      });
      
      // Fallback timeout
      setTimeout(() => {
        console.log("[Window] ⚠️  Popup ready timeout, assuming ready");
        resolve();
      }, 500);
    });
    
    console.log("[Window] ✓ Popup preload complete");
  } catch (error) {
    console.error("[Window] Failed to preload popup:", error);
  }
}

export async function openPopupWindow(result: TranslationResult) {
  try {
    console.log("[Window] Opening popup window...");
    
    // Try to get existing window first
    const existingWindow = await WebviewWindow.getByLabel("popup");
    
    if (existingWindow) {
      console.log("[Window] Popup window already exists, emitting result...");
      
      // Emit result
      await existingWindow.emit("translation-result", result);
      console.log("[Window] ✓ Result emitted to existing window");
      
      // Wait for React to render result, then show
      await new Promise(resolve => setTimeout(resolve, 50));
      
      // Show and focus
      await existingWindow.show();
      await existingWindow.setFocus();
      console.log("[Window] ✓ Window shown");
      
      return existingWindow;
    }

    // This shouldn't happen if preload worked, but create new popup
    console.log("[Window] Popup not found, creating new one (slow path)...");
    
    const newPopup = new WebviewWindow("popup", {
      url: "/popup",
      title: "AutoTrans",
      width: 500,
      height: 400,
      resizable: true,
      center: true,
      alwaysOnTop: false,
      skipTaskbar: false,
      visible: true,
      decorations: false,
      transparent: false,
    });
    
    await new Promise((resolve) => {
      newPopup.once("tauri://created", () => {
        console.log("[Window] ✓ New popup created");
        resolve(true);
      });
    });
    
    // Wait for popup ready
    await new Promise(resolve => setTimeout(resolve, 200));
    
    // Emit result
    await newPopup.emit("translation-result", result);
    await new Promise(resolve => setTimeout(resolve, 50));
    await newPopup.show();
    await newPopup.setFocus();
    
    return newPopup;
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
