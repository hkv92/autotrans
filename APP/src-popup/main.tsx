import React from "react";
import ReactDOM from "react-dom/client";
import { PopupApp } from "./App";
import "../src/index.css";

// DEBUG: Verify popup script loads
console.log("🚀 [POPUP-MAIN] main.tsx loaded at", Date.now());
console.log("🚀 [POPUP-MAIN] DOM root element:", document.getElementById("root"));

// TEMP: Disable StrictMode to test re-mount issue
ReactDOM.createRoot(document.getElementById("root")!).render(
  <PopupApp />
);

console.log("🚀 [POPUP-MAIN] React render called at", Date.now());
