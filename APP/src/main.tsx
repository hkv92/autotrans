import React from "react";
import ReactDOM from "react-dom/client";
import App from "./App";
import { AppErrorBoundary } from "./components/ErrorBoundary";
import { VoiceOverlayWindow } from "./components/VoiceOverlayWindow";
import "./index.css";

// Overlay ghi âm dùng chung index.html với cửa sổ Cài đặt, phân biệt bằng label cửa sổ.
// Phải đặt nền trong suốt trước khi render để không nháy nền trắng.
const label: string | undefined = (window as any).__TAURI_INTERNALS__?.metadata?.currentWindow?.label;
const isOverlay = label === "voice_overlay";

if (isOverlay) {
  document.documentElement.setAttribute("data-overlay", "voice");
  document.body.setAttribute("data-overlay", "voice");
}

ReactDOM.createRoot(document.getElementById("root") as HTMLElement).render(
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
