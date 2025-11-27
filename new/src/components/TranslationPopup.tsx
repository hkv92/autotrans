import { useState, useEffect, useRef } from "react";
import { useClipboard } from "@/hooks/useClipboard";
import { useSettings } from "@/hooks/useSettings";
import { TranslationResult } from "@/types/translation";
import { Button } from "./ui/button";
import {
  Copy,
  Check,
  X,
} from "lucide-react";
import { useToast } from "@/hooks/use-toast";
import { listen } from "@tauri-apps/api/event";
import { getCurrentWindow } from "@tauri-apps/api/window";

export function TranslationPopup() {
  const { settings, loadSettings } = useSettings();
  const { setClipboardText } = useClipboard();
  const { toast } = useToast();

  const [result, setResult] = useState<TranslationResult | null>(null);
  const [copied, setCopied] = useState(false);
  const contentRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    console.log("🎨 [Popup] TranslationPopup mounted");
    loadSettings();

    // Notify backend that popup is ready (so it can show window)
    const notifyReady = async () => {
      try {
        const current = getCurrentWindow();
        
        // Wait a bit for React to fully render
        setTimeout(async () => {
          await current.emit("popup-ready");
          console.log("✓ [Popup] Notified backend that popup is ready");
        }, 100);
      } catch (e) {
        console.error("Failed to notify ready:", e);
      }
    };
    
    notifyReady();

    // Listen for translation result from main window
    console.log("👂 [Popup] Setting up result listener...");
    let unlisten: (() => void) | null = null;
    
    const setupListener = async () => {
      unlisten = await listen<TranslationResult>("translation-result", (event) => {
        console.log("📨 [Popup] *** RECEIVED translation-result ***", event.payload);
        console.log("⚡ [Popup] Displaying result immediately!");
        setResult(event.payload);
      });
      console.log("✓ [Popup] Result listener setup complete");
    };

    setupListener();

    // IMPORTANT: Only cleanup when component truly unmounts (window closes)
    // DO NOT cleanup when popup just hides
    return () => {
      console.log("🧹 [Popup] Component unmounting - cleaning up listener");
      if (unlisten) {
        unlisten();
      }
    };
  }, []);

  useEffect(() => {
    if (settings) {
      // Settings loaded
    }
  }, [settings]);

  // Auto-resize window based on content height (max 600px)
  useEffect(() => {
    if (!result || !contentRef.current) return;

    const resizeWindow = async () => {
      try {
        const contentHeight = contentRef.current!.scrollHeight;
        const windowWidth = 500; // Keep width fixed
        const minHeight = 40;
        const maxHeight = 600;
        
        // Calculate desired height (content + padding)
        const desiredHeight = Math.min(Math.max(contentHeight + 100, minHeight), maxHeight);
        
        const currentWindow = getCurrentWindow();
        const { LogicalSize } = await import("@tauri-apps/api/dpi");
        await currentWindow.setSize(new LogicalSize(windowWidth, desiredHeight));
        console.log(`[Popup] Resized window to ${windowWidth}x${desiredHeight} (content: ${contentHeight}px)`);
      } catch (error) {
        console.error("[Popup] Failed to resize window:", error);
      }
    };

    // Wait a bit for content to render
    setTimeout(resizeWindow, 100);
  }, [result]);

  // Translation happens in WorkflowOrchestrator before popup opens
  // No need for local translation functions - just display the result

  const handleCopy = async () => {
    if (result?.translated_text) {
      const success = await setClipboardText(result.translated_text);
      if (success) {
        setCopied(true);
        toast({
          title: "Copied!",
          description: "Translation copied to clipboard",
        });
        setTimeout(() => setCopied(false), 2000);
      }
    }
  };

  const handleClose = () => {
    // Hide window instead of closing to preserve listener
    console.log("[Popup] Hiding window (not closing)...");
    getCurrentWindow().hide();
  };

  // Don't show anything until result is available (avoid flashing)
  if (!result) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-background">
        {/* Empty - waiting for result */}
      </div>
    );
  }

  // Language name mapping removed - not currently needed in simple popup

  return (
    <div className="h-screen bg-background p-6 overflow-hidden flex flex-col">
      <div className="max-w-2xl mx-auto w-full flex flex-col flex-1 min-h-0">
        {/* Header - Only Copy and Close buttons */}
        <div className="flex items-center justify-end gap-2 mb-4 flex-shrink-0">
          <Button
            size="sm"
            variant="outline"
            onClick={handleCopy}
            className="gap-2"
          >
            {copied ? (
              <>
                <Check className="h-4 w-4" />
                Copied
              </>
            ) : (
              <>
                <Copy className="h-4 w-4" />
                Copy
              </>
            )}
          </Button>
          <Button
            size="sm"
            variant="ghost"
            onClick={handleClose}
          >
            <X className="h-4 w-4" />
          </Button>
        </div>

        {/* Translation Result - With scroll if needed */}
        <div 
          ref={contentRef}
          className="text-lg leading-relaxed overflow-y-auto flex-1"
        >
          {result.translated_text}
        </div>
      </div>
    </div>
  );
}
