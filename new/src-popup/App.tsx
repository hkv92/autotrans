/**
 * PopupApp - Main React popup window component
 * Replaces 600+ lines of vanilla JS with clean React hooks
 */

import { useRef, useEffect, useState, useMemo, useCallback } from "react";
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
  
  // Copy feedback state
  const [showCopySuccess, setShowCopySuccess] = useState(false);
  
  // Auto-scroll to top when result changes
  useEffect(() => {
    if (textareaRef.current && result) {
      textareaRef.current.scrollTop = 0;
    }
  }, [result]);
  
  // Format language display - lowercase
  const sourceLang = result?.source_language === "auto" 
    ? "auto" 
    : (result?.source_language || "").toLowerCase();
  const targetLang = (result?.target_language || "vi").toLowerCase();
  const langText = `${sourceLang} → ${targetLang}`;
  
  // Handlers (memoized to prevent re-renders)
  const handleCopy = useCallback(async () => {
    console.log("🔵 Copy button clicked!");
    console.log("🔍 showCopySuccess BEFORE:", showCopySuccess);
    logger.debug("Copy button clicked");
    
    if (!result) {
      console.log("❌ No result to copy");
      return;
    }
    
    try {
      await navigator.clipboard.writeText(result.translated_text);
      console.log("✅ Text copied to clipboard:", result.translated_text.substring(0, 50));
      logger.debug("Text copied to clipboard");
      
      // Show checkmark feedback
      console.log("🔄 Setting showCopySuccess to TRUE");
      setShowCopySuccess(true);
      console.log("🔍 showCopySuccess AFTER setState:", showCopySuccess);
      
      // Reset after 2 seconds
      setTimeout(() => {
        console.log("⏰ 2 seconds passed, resetting to FALSE");
        setShowCopySuccess(false);
      }, 2000);
    } catch (error) {
      console.error("❌ Copy failed:", error);
      logger.error("Copy failed", error);
    }
  }, [result]);
  
  const handleLock = useCallback(async () => {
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
  }, [isLocked, updateSetting]);
  
  const handlePin = useCallback(async () => {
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
  }, [isPinned, updateSetting]);
  
  const handleClose = useCallback(async () => {
    console.log("🔵 Close button clicked!");
    logger.debug("Close button clicked");
    
    try {
      await currentWindow.hide();
      console.log("✅ Window hidden");
    } catch (error) {
      console.error("❌ Hide failed:", error);
      logger.error("Hide failed", error);
    }
  }, [currentWindow]);
  
  const handleDragStart = useCallback(async (e: React.MouseEvent) => {
    console.log("🔵 Drag started");
    e.preventDefault();
    
    try {
      await currentWindow.startDragging();
      console.log("✅ Dragging started");
    } catch (error) {
      console.error("❌ Start dragging failed:", error);
    }
  }, [currentWindow]);
  
  // Debug render
  const renderTimestamp = Date.now();
  console.log(`🎨 [POPUP-TIMING ${renderTimestamp}] RENDER - result:`, result?.translated_text?.substring(0, 50), "isVisible:", isVisible, "showCopySuccess:", showCopySuccess);
  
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
            {showCopySuccess ? (
              <svg viewBox="0 0 24 24" fill="none" stroke="#E81123" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <polyline points="20 6 9 17 4 12" />
              </svg>
            ) : (
              <svg viewBox="0 0 24 24" fill="none" stroke="#000000" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <rect x="9" y="9" width="13" height="13" rx="2" ry="2" />
                <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1" />
              </svg>
            )}
          </button>
          
          {/* Lock Button */}
          <button
            className="popup-btn lock"
            onClick={handleLock}
            data-tooltip="Khóa để tránh chọn nhầm text"
          >
            {isLocked ? (
              <svg viewBox="0 0 24 24" fill="none" stroke="#E81123" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <rect x="3" y="11" width="18" height="11" rx="2" ry="2" />
                <path d="M7 11V7a5 5 0 0 1 10 0v4" />
              </svg>
            ) : (
              <svg viewBox="0 0 24 24" fill="none" stroke="#000000" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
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
            <svg viewBox="0 0 24 24" fill="none" stroke={isPinned ? "#E81123" : "#000000"} strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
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
            <svg viewBox="0 0 24 24" fill="none" stroke="#000000" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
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
