import React from "react";
import ReactDOM from "react-dom/client";
import App from "./App";
import { AppErrorBoundary } from "./components/ErrorBoundary";
import { VoiceOverlayWindow } from "./components/VoiceOverlayWindow";
import "./globals.css";

// Detect window type SYNCHRONOUSLY using window.__TAURI_INTERNALS__
function detectWindowTypeSync(): boolean {
  try {
    // @ts-ignore - Access Tauri internals
    const internals = (window as any).__TAURI_INTERNALS__;
    console.log("🔍 [Overlay] __TAURI_INTERNALS__:", internals);
    console.log("🔍 [Overlay] metadata:", internals?.metadata);
    console.log("🔍 [Overlay] currentWindow:", internals?.metadata?.currentWindow);

    const label = internals?.metadata?.currentWindow?.label;
    console.log("🚀 [Overlay] Window label (sync):", label);
    console.log("🚀 [Overlay] Is voice_overlay?:", label === "voice_overlay");

    return label === "voice_overlay";
  } catch (e) {
    console.error("❌ [Overlay] Failed to detect window type:", e);
    return false;
  }
}

// Detect NGAY va set attribute + style TRUOC KHI render
const isOverlay = detectWindowTypeSync();
console.log("🎯 [Overlay] isOverlay:", isOverlay);

if (isOverlay) {
  console.log("🎤 [Overlay] Setting data-overlay attribute and transparent background");
  document.documentElement.setAttribute("data-overlay", "voice");
  document.body.setAttribute("data-overlay", "voice");

  // Force transparent background NGAY bang inline style
  document.documentElement.style.background = "transparent";
  document.documentElement.style.backgroundColor = "transparent";
  document.body.style.background = "transparent";
  document.body.style.backgroundColor = "transparent";

  console.log("✅ [Overlay] Attributes and styles set");
} else {
  console.log("ℹ️ [Main] This is main window, not overlay");
}

// Render appropriate component
const root = ReactDOM.createRoot(document.getElementById("root") as HTMLElement);
root.render(
  <React.StrictMode>
    {isOverlay ? (
      <VoiceOverlayWindow />
    ) : (
      <AppErrorBoundary>
        <App />
      </AppErrorBoundary>
    )}
  </React.StrictMode>
);
