/**
 * PopupApp - Main React popup window component
 * Replaces 600+ lines of vanilla JS with clean React hooks
 */

import { useRef, useEffect } from "react";
import { getCurrentWebviewWindow } from "@tauri-apps/api/webviewWindow";
import { usePopupState } from "./hooks/usePopupState";
import { useAutoCloseTimer } from "./hooks/useAutoCloseTimer";
import { useTranslationListener } from "./hooks/useTranslationListener";
import { logger } from "../src/lib/logger";

export function PopupApp() {
  const { settings, updateSetting, isLocked, isPinned, autoCloseSeconds } = usePopupState();
  const { result, isVisible } = useTranslationListener();
  const { pause, resume } = useAutoCloseTimer(result, autoCloseSeconds);
  const containerRef = useRef<HTMLDivElement>(null);
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const currentWindow = getCurrentWebviewWindow();
  
  // Auto-scroll to top when result changes
  useEffect(() => {
    if (textareaRef.current && result) {
      textareaRef.current.scrollTop = 0;
    }
  }, [result]);
  
  // Format language display
  const capitalize = (str: string) => 
    str ? str.charAt(0).toUpperCase() + str.slice(1).toLowerCase() : "";
  
  const sourceLang = result?.source_language === "auto" 
    ? "Auto" 
    : capitalize(result?.source_language || "");
  const targetLang = capitalize(result?.target_language || "Vi");
  const langText = `${sourceLang} → ${targetLang}`;
  
  // Handlers
  const handleCopy = async () => {
    console.log("🔵 Copy button clicked!");
    logger.debug("Copy button clicked");
    
    if (!result) {
      console.log("❌ No result to copy");
      return;
    }
    
    try {
      await navigator.clipboard.writeText(result.translated_text);
      console.log("✅ Text copied to clipboard:", result.translated_text.substring(0, 50));
      logger.debug("Text copied to clipboard");
      // TODO: Show check icon feedback
    } catch (error) {
      console.error("❌ Copy failed:", error);
      logger.error("Copy failed", error);
    }
  };
  
  const handleLock = async () => {
    console.log("🔵 Lock button clicked! Current:", isLocked, "→ New:", !isLocked);
    logger.debug(`Lock button clicked: ${isLocked} → ${!isLocked}`);
    
    try {
      await updateSetting({ locked: !isLocked });
      console.log("✅ Lock toggled successfully");
      logger.debug(`Lock toggled: ${!isLocked}`);
    } catch (error) {
      console.error("❌ Lock toggle failed:", error);
      logger.error("Lock toggle failed", error);
    }
  };
  
  const handlePin = async () => {
    console.log("🔵 Pin button clicked! Current:", isPinned, "→ New:", !isPinned);
    logger.debug(`Pin button clicked: ${isPinned} → ${!isPinned}`);
    
    try {
      await updateSetting({ pinned: !isPinned });
      console.log("✅ Pin toggled successfully");
      logger.debug(`Pin toggled: ${!isPinned}`);
    } catch (error) {
      console.error("❌ Pin toggle failed:", error);
      logger.error("Pin toggle failed", error);
    }
  };
  
  const handleClose = async () => {
    console.log("🔵 Close button clicked!");
    logger.debug("Close button clicked");
    
    try {
      await currentWindow.hide();
      console.log("✅ Window hidden");
    } catch (error) {
      console.error("❌ Hide failed:", error);
      logger.error("Hide failed", error);
    }
  };
  
  const handleDragStart = async (e: React.MouseEvent) => {
    console.log("🔵 Drag started");
    e.preventDefault();
    
    try {
      await currentWindow.startDragging();
      console.log("✅ Dragging started");
    } catch (error) {
      console.error("❌ Start dragging failed:", error);
    }
  };
  
  return (
    <div
      ref={containerRef}
      className={`popup-container ${isVisible ? "visible" : ""}`}
      onMouseEnter={pause}
      onMouseLeave={resume}
    >
      {/* Titlebar */}
      <div className="popup-titlebar">
        <div 
          className="popup-lang-info"
          onMouseDown={handleDragStart}
        >
          {langText}
        </div>
        
        <div className="popup-buttons">
          {/* Copy Button */}
          <button
            className="popup-btn copy"
            onClick={handleCopy}
            data-tooltip="Copy toàn bộ văn bản"
          >
            <svg viewBox="0 0 24 24" fill="none" stroke="#4CAF50" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <rect x="9" y="9" width="13" height="13" rx="2" ry="2" />
              <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1" />
            </svg>
          </button>
          
          {/* Lock Button */}
          <button
            className="popup-btn lock"
            onClick={handleLock}
            data-tooltip="Khóa để tránh chọn nhầm text"
          >
            {isLocked ? (
              <svg viewBox="0 0 24 24" fill="none" stroke="#F44336" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <rect x="3" y="11" width="18" height="11" rx="2" ry="2" />
                <path d="M7 11V7a5 5 0 0 1 10 0v4" />
              </svg>
            ) : (
              <svg viewBox="0 0 24 24" fill="none" stroke="#FF9800" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <rect x="3" y="11" width="18" height="11" rx="2" ry="2" />
                <path d="M7 11V7a5 5 0 0 1 9.9-1" />
              </svg>
            )}
          </button>
          
          {/* Pin Button */}
          <button
            className="popup-btn pin"
            onClick={handlePin}
            data-tooltip="Giữ popup luôn hiển thị trên cùng"
          >
            <svg viewBox="0 0 24 24" fill="none" stroke={isPinned ? "#F44336" : "#2196F3"} strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <line x1="12" y1="17" x2="12" y2="22" />
              <path d="M5 17h14v-1.76a2 2 0 0 0-1.11-1.79l-1.78-.9A2 2 0 0 1 15 10.76V6h1a2 2 0 0 0 0-4H8a2 2 0 0 0 0 4h1v4.76a2 2 0 0 1-1.11 1.79l-1.78.9A2 2 0 0 0 5 15.24Z" />
            </svg>
          </button>
          
          {/* Close Button */}
          <button
            className="popup-btn close"
            onClick={handleClose}
            data-tooltip="Đóng"
          >
            <svg viewBox="0 0 24 24" fill="none" stroke="#F44336" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <line x1="18" y1="6" x2="6" y2="18" />
              <line x1="6" y1="6" x2="18" y2="18" />
            </svg>
          </button>
        </div>
      </div>
      
      {/* Content */}
      <div className="popup-content">
        <textarea
          ref={textareaRef}
          className={`popup-textarea ${isLocked ? "locked" : ""}`}
          value={result?.translated_text || ""}
          readOnly={isLocked}
          onChange={(e) => {
            if (!isLocked && result) {
              // Allow editing if unlocked
              // Note: This doesn't persist, just allows user to edit temporarily
            }
          }}
        />
        {isLocked && <div className="popup-drag-overlay active" onMouseDown={handleDragStart} />}
      </div>
    </div>
  );
}
