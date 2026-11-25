import ReactDOM from "react-dom/client";
import { PopupApp } from "./App";
import "../src/index.css";

// TEMP: Disable StrictMode to test re-mount issue
ReactDOM.createRoot(document.getElementById("root")!).render(<PopupApp />);
