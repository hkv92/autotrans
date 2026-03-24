import React from "react";
import ReactDOM from "react-dom/client";
import { VoiceOverlayWindow } from "../components/VoiceOverlayWindow";
import "../globals.css";

console.log("🎤 [Overlay] ========== OVERLAY WINDOW STARTING ==========");
console.log("🎤 [Overlay] Location:", window.location.href);

// Test listen event ngay
import { listen } from "@tauri-apps/api/event";

listen("voice-event", (event) => {
  console.log("🎤 [Overlay] ✅ RAW EVENT RECEIVED:", event.payload);
}).then(() => {
  console.log("🎤 [Overlay] Event listener registered");
});

ReactDOM.createRoot(document.getElementById("root")!).render(
  <React.StrictMode>
    <VoiceOverlayWindow />
  </React.StrictMode>
);

console.log("🎤 [Overlay] React app mounted");
