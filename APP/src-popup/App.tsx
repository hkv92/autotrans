/**
 * PopupApp - cửa sổ kết quả dịch.
 *
 * - Kết quả dịch: useTranslationListener (tự xóa khi cửa sổ ẩn)
 * - Khóa/ghim/tự đóng: usePopupState (lưu vào cài đặt)
 * - Trạng thái "đã copy" là state cục bộ, xóa khi cửa sổ ẩn
 */

import { useRef, useEffect, useState, useCallback } from "react";
import { getCurrentWebviewWindow } from "@tauri-apps/api/webviewWindow";
import { Check, Copy, Lock, LockOpen, Pin, X } from "lucide-react";
import { usePopupState } from "./hooks/usePopupState";
import { useAutoCloseTimer } from "./hooks/useAutoCloseTimer";
import { useTranslationListener } from "./hooks/useTranslationListener";
import { logger } from "../src/lib/logger";

export function PopupApp() {
  const { updateSetting, isLocked, isPinned, autoCloseSeconds } = usePopupState();
  const { result, isVisible } = useTranslationListener();
  const { pause, resume } = useAutoCloseTimer(result, autoCloseSeconds);
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  // getCurrentWebviewWindow() trả về instance mới mỗi lần gọi, giữ cố định bằng ref
  const currentWindowRef = useRef(getCurrentWebviewWindow());

  const [showCopySuccess, setShowCopySuccess] = useState(false);

  useEffect(() => {
    const unlisten = currentWindowRef.current.listen("tauri://window-hide", () => {
      setShowCopySuccess(false);
    });
    return () => {
      unlisten.then((fn) => fn());
    };
  }, []);

  useEffect(() => {
    if (textareaRef.current && result) textareaRef.current.scrollTop = 0;
  }, [result]);

  const sourceLang = (result?.source_language || "").toLowerCase();
  const targetLang = (result?.target_language || "vi").toLowerCase();
  const langText = `${sourceLang || "auto"} → ${targetLang}`;

  const handleCopy = useCallback(async () => {
    if (!result) return;
    try {
      await navigator.clipboard.writeText(result.translated_text);
      setShowCopySuccess(true);
      setTimeout(() => setShowCopySuccess(false), 2000);
    } catch (error) {
      logger.error("Copy failed", error);
    }
  }, [result]);

  const handleLock = useCallback(async () => {
    try {
      await updateSetting({ locked: !isLocked });
    } catch (error) {
      logger.error("Lock toggle failed", error);
    }
  }, [isLocked, updateSetting]);

  const handlePin = useCallback(async () => {
    try {
      await updateSetting({ pinned: !isPinned });
    } catch (error) {
      logger.error("Pin toggle failed", error);
    }
  }, [isPinned, updateSetting]);

  const handleClose = useCallback(async () => {
    try {
      await currentWindowRef.current.hide();
    } catch (error) {
      logger.error("Hide failed", error);
    }
  }, []);

  const handleDragStart = useCallback(async (e: React.MouseEvent) => {
    e.preventDefault();
    try {
      await currentWindowRef.current.startDragging();
    } catch (error) {
      logger.error("Dragging failed", error);
    }
  }, []);

  return (
    <div
      className={`h-full flex flex-col transition-opacity duration-150 ${isVisible ? "opacity-100" : "opacity-0"}`}
      onMouseEnter={pause}
      onMouseLeave={resume}
    >
      <div className="flex items-center justify-between gap-2 px-2.5 pt-2 pb-1.5 shrink-0">
        <div
          className="flex-1 cursor-move select-none text-[12px] font-bold font-mono text-gray-600"
          onMouseDown={handleDragStart}
        >
          {langText}
        </div>

        <div className="flex items-center gap-1.5">
          <button className={`neu-icon ${showCopySuccess ? "is-on" : ""}`} title="Copy toàn bộ văn bản" onClick={handleCopy}>
            {showCopySuccess ? <Check size={12} /> : <Copy size={12} />}
          </button>
          <button
            className={`neu-icon ${isLocked ? "is-on" : ""}`}
            title="Khóa để tránh chọn nhầm chữ"
            onClick={handleLock}
          >
            {isLocked ? <Lock size={12} /> : <LockOpen size={12} />}
          </button>
          <button
            className={`neu-icon ${isPinned ? "is-on" : ""}`}
            title="Giữ popup luôn nằm trên cùng"
            onClick={handlePin}
          >
            <Pin size={12} />
          </button>
          <button className="neu-icon is-close" title="Đóng" onClick={handleClose}>
            <X size={12} />
          </button>
        </div>
      </div>

      <div className="neu-in relative flex-1 min-h-0 mx-2.5 mb-2.5 overflow-hidden">
        <textarea
          ref={textareaRef}
          className={`popup-textarea ${isLocked ? "locked" : ""}`}
          value={result?.translated_text || ""}
          readOnly
        />
        {isLocked && <div className="absolute inset-0 cursor-move" onMouseDown={handleDragStart} />}
      </div>
    </div>
  );
}
