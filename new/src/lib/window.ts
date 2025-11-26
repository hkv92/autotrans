import { WebviewWindow } from "@tauri-apps/api/webviewWindow";

export async function openPopupWindow() {
  try {
    // Check if popup window already exists
    const existing = WebviewWindow.getByLabel("popup");
    if (existing) {
      await existing.show();
      await existing.setFocus();
      return;
    }

    // Create new popup window
    const popup = new WebviewWindow("popup", {
      url: "popup.html",
      title: "AutoTrans",
      width: 500,
      height: 400,
      resizable: true,
      center: true,
      alwaysOnTop: false,
      skipTaskbar: false,
    });

    // Wait for window to be ready
    await popup.once("tauri://created", () => {
      console.log("Popup window created");
    });

    await popup.once("tauri://error", (e) => {
      console.error("Error creating popup window:", e);
    });

    return popup;
  } catch (error) {
    console.error("Failed to open popup window:", error);
    return null;
  }
}

export async function closePopupWindow() {
  try {
    const popup = WebviewWindow.getByLabel("popup");
    if (popup) {
      popup.close();
    }
  } catch (error) {
    console.error("Failed to close popup window:", error);
  }
}

export async function togglePopupAlwaysOnTop(alwaysOnTop: boolean) {
  try {
    const popup = WebviewWindow.getByLabel("popup");
    if (popup) {
      popup.setAlwaysOnTop(alwaysOnTop);
    }
  } catch (error) {
    console.error("Failed to toggle always on top:", error);
  }
}
