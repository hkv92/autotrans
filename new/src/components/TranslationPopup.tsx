import { useState, useEffect } from "react";
import { useTranslation } from "@/hooks/useTranslation";
import { useClipboard } from "@/hooks/useClipboard";
import { useSettings } from "@/hooks/useSettings";
import { TranslationResult } from "@/types/translation";
import { Button } from "./ui/button";
import { Card } from "./ui/card";
import {
  Copy,
  Check,
  X,
  Loader2,
} from "lucide-react";
import { useToast } from "@/hooks/use-toast";
import { listen } from "@tauri-apps/api/event";

export function TranslationPopup() {
  const { settings, loadSettings } = useSettings();
  const { translateSmart, loading } = useTranslation();
  const { getClipboardText, setClipboardText } = useClipboard();
  const { toast } = useToast();

  const [result, setResult] = useState<TranslationResult | null>(null);
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    console.log("🎨 [Popup] TranslationPopup mounted");
    loadSettings();

    // Notify backend that popup is ready (so it can show window)
    const notifyReady = async () => {
      try {
        const { getCurrent } = await import("@tauri-apps/api/window");
        const current = getCurrent();
        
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

  const loadFromClipboard = async () => {
    const text = await getClipboardText();
    if (text && text.trim()) {
      performTranslation(text.trim());
    }
  };

  const performTranslation = async (text: string) => {
    console.log("🔄 [Popup] performTranslation called with text:", text.substring(0, 50));
    
    if (!settings) {
      console.error("❌ [Popup] No settings available!");
      return;
    }

    await performTranslationWithSettings(text, settings);
  };

  const performTranslationWithSettings = async (text: string, settingsToUse: any) => {
    console.log("🌐 [Popup] Calling translateSmart with:", {
      text: text.substring(0, 50) + "...",
      primary: settingsToUse.primary_language,
      secondary: settingsToUse.secondary_language
    });

    const translationResult = await translateSmart(
      text,
      settingsToUse.primary_language,
      settingsToUse.secondary_language
    );

    console.log("📥 [Popup] Translation result received:", translationResult);

    if (translationResult) {
      console.log("✅ [Popup] Setting result to state");
      setResult(translationResult);
    } else {
      console.error("❌ [Popup] Translation result is null/undefined");
    }
  };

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
    import("@tauri-apps/api/window").then(({ getCurrent }) => {
      getCurrent().hide();
    });
  };

  // Don't show anything until result is available (avoid flashing)
  if (!result) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-background">
        {/* Empty - waiting for result */}
      </div>
    );
  }

  const getLanguageName = (code: string): string => {
    const languages: Record<string, string> = {
      vi: "Vietnamese",
      en: "English",
      ja: "Japanese",
      ko: "Korean",
      zh: "Chinese",
      fr: "French",
      de: "German",
      es: "Spanish",
      ru: "Russian",
      th: "Thai",
    };
    return languages[code] || code.toUpperCase();
  };

  return (
    <div className="min-h-screen bg-background p-6">
      <div className="max-w-2xl mx-auto">
        {/* Header - Only Copy and Close buttons */}
        <div className="flex items-center justify-end gap-2 mb-4">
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

        {/* Translation Result - Simple */}
        <div className="text-lg leading-relaxed">
          {result.translated_text}
        </div>
      </div>
    </div>
  );
}
