import { useState, useEffect } from "react";
import { getCurrentWindow } from "@tauri-apps/api/window";
import { useLicense } from "@/hooks/useLicense";
import type { LicenseState } from "@/types/license";

interface TitleBarProps {
  title?: string;
  onBadgeClick?: (state: LicenseState) => void;
}

export function TitleBar({ title = "AutoTrans", onBadgeClick }: TitleBarProps) {
  const [licenseState, setLicenseState] = useState<LicenseState | null>(null);
  const { getLicenseState } = useLicense();
  const appWindow = getCurrentWindow();

  useEffect(() => {
    loadLicenseState();
  }, []);

  const loadLicenseState = async () => {
    console.log("🔍 [TITLEBAR] Loading license state...");
    try {
      const state = await getLicenseState();
      console.log("✅ [TITLEBAR] License state loaded:", state);
      setLicenseState(state);
    } catch (err) {
      console.error("❌ [TITLEBAR] Failed to load license state:", err);
      // Default to Trial if failed
      setLicenseState("Trial");
    }
  };

  const handleMinimize = () => {
    appWindow.minimize();
  };

  const handleMaximize = () => {
    appWindow.toggleMaximize();
  };

  const handleClose = () => {
    appWindow.close();
  };

  const handleBadgeClick = () => {
    console.log("🔍 [TITLEBAR] Badge clicked, licenseState:", licenseState);
    if (onBadgeClick) {
      // Default to Trial if state not loaded yet
      onBadgeClick(licenseState || "Trial");
    }
  };

  return (
    <div className="flex flex-col bg-white select-none">
      {/* Titlebar content */}
      <div className="flex items-center justify-between h-8">
        {/* Left: Draggable area with Title + Badge */}
        <div className="flex items-center gap-2 px-3 flex-1 relative">
          {/* Drag region fills entire left side BEHIND content */}
          <div className="absolute inset-0" data-tauri-drag-region></div>
          
          {/* Title (relative to appear above drag region) */}
          <span className="text-xs font-medium text-gray-700 relative z-10">{title}</span>
          
          {/* Trial/Pro Badge - relative z-10 to be above drag region, clickable */}
          <button
            onClick={handleBadgeClick}
            className="px-2 py-0 rounded text-[10px] font-bold leading-none transition-all hover:scale-105 active:scale-95 cursor-pointer border-0 outline-none relative z-10"
            style={{
              backgroundColor: 'transparent',
              color: licenseState === "Pro" ? '#4CAF50' : '#FF6F00',
            }}
            title={licenseState === "Pro" ? "PRO License" : "Trial Mode"}
          >
            {licenseState === "Pro" ? "PRO" : licenseState === "Pending" ? "PENDING" : "TRIAL"}
          </button>
        </div>

        {/* Right: Window Controls */}
        <div className="flex">
          <button
            onClick={handleMinimize}
            className="w-12 h-8 flex items-center justify-center hover:bg-gray-100 transition-colors"
            title="Minimize"
          >
            <svg width="10" height="1" viewBox="0 0 10 1">
              <rect width="10" height="1" fill="currentColor" />
            </svg>
          </button>
          
          <button
            onClick={handleMaximize}
            className="w-12 h-8 flex items-center justify-center hover:bg-gray-100 transition-colors"
            title="Maximize"
          >
            <svg width="10" height="10" viewBox="0 0 10 10">
              <path d="M0,0 L10,0 L10,10 L0,10 Z M1,1 L1,9 L9,9 L9,1 Z" fill="currentColor" />
            </svg>
          </button>
          
          <button
            onClick={handleClose}
            className="w-12 h-8 flex items-center justify-center hover:bg-red-500 hover:text-white transition-colors"
            title="Close"
          >
            <svg width="10" height="10" viewBox="0 0 10 10">
              <path d="M0,0 L10,10 M10,0 L0,10" stroke="currentColor" strokeWidth="1" />
            </svg>
          </button>
        </div>
      </div>
      
      {/* Border line below titlebar - won't be covered by hover */}
      <div className="h-px bg-gray-200"></div>
    </div>
  );
}
