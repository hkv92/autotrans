import ReactDOM from "react-dom/client";
import { TranslationPopup } from "./components/TranslationPopup";
import "./globals.css";

// Don't use StrictMode in popup to avoid double mount/unmount
// which causes event listener cleanup issues
ReactDOM.createRoot(document.getElementById("root")!).render(
  <TranslationPopup />
);
