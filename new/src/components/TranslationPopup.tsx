import { useState, useEffect } from "react";
import { useTranslation } from "@/hooks/useTranslation";
import { useClipboard } from "@/hooks/useClipboard";
import { useSettings } from "@/hooks/useSettings";
import { TranslationResult } from "@/types/translation";
import { Button } from "./ui/button";
import { Card } from "./ui/card";
import { Badge } from "./ui/badge";
import {
  Copy,
  Check,
  Pin,
  PinOff,
  Lock,
  Unlock,
  X,
  Loader2,
  ArrowRight,
} from "lucide-react";
import { useToast } from "@/hooks/use-toast";

export function TranslationPopup() {
  const { settings, loadSettings } = useSettings();
  const { translateSmart, loading } = useTranslation();
  const { getClipboardText, setClipboardText } = useClipboard();
  const { toast } = useToast();

  const [result, setResult] = useState<TranslationResult | null>(null);
  const [copied, setCopied] = useState(false);
  const [pinned, setPinned] = useState(false);
  const [locked, setLocked] = useState(false);

  useEffect(() => {
    loadSettings();
    loadFromClipboard();
  }, []);

  useEffect(() => {
    if (settings) {
      setPinned(settings.pinned);
      setLocked(settings.locked);
    }
  }, [settings]);

  const loadFromClipboard = async () => {
    const text = await getClipboardText();
    if (text && text.trim()) {
      performTranslation(text.trim());
    }
  };

  const performTranslation = async (text: string) => {
    if (!settings) return;

    const translationResult = await translateSmart(
      text,
      settings.primary_language,
      settings.secondary_language
    );

    if (translationResult) {
      setResult(translationResult);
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
    // In production, this would close the window
    window.close();
  };

  if (loading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-background p-4">
        <Card className="p-8 flex flex-col items-center gap-4">
          <Loader2 className="h-8 w-8 animate-spin text-primary" />
          <p className="text-sm text-muted-foreground">Translating...</p>
        </Card>
      </div>
    );
  }

  if (!result) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-background p-4">
        <Card className="p-8 flex flex-col items-center gap-4">
          <p className="text-sm text-muted-foreground">No translation result</p>
          <Button onClick={loadFromClipboard} size="sm">
            Retry
          </Button>
        </Card>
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
    <div className="min-h-screen bg-background p-4">
      <div className="max-w-2xl mx-auto space-y-4">
        {/* Header */}
        <div className="flex items-center justify-between">
          <div className="flex items-center gap-2">
            <Badge variant="secondary" className="gap-1">
              {getLanguageName(result.source_language)}
              <ArrowRight className="h-3 w-3" />
              {getLanguageName(result.target_language)}
            </Badge>
            {result.smart_routing && (
              <Badge variant="outline">Smart</Badge>
            )}
          </div>

          <div className="flex items-center gap-1">
            <Button
              size="icon"
              variant="ghost"
              onClick={() => setPinned(!pinned)}
              title={pinned ? "Unpin" : "Pin on top"}
            >
              {pinned ? (
                <Pin className="h-4 w-4" />
              ) : (
                <PinOff className="h-4 w-4" />
              )}
            </Button>
            <Button
              size="icon"
              variant="ghost"
              onClick={() => setLocked(!locked)}
              title={locked ? "Unlock" : "Lock"}
            >
              {locked ? (
                <Lock className="h-4 w-4" />
              ) : (
                <Unlock className="h-4 w-4" />
              )}
            </Button>
            <Button
              size="icon"
              variant="ghost"
              onClick={handleClose}
              title="Close"
            >
              <X className="h-4 w-4" />
            </Button>
          </div>
        </div>

        {/* Original Text */}
        <Card className="p-4">
          <div className="space-y-2">
            <div className="flex items-center justify-between">
              <span className="text-xs font-medium text-muted-foreground">
                Original ({getLanguageName(result.detected_language)})
              </span>
            </div>
            <p className="text-sm">{result.original_text}</p>
          </div>
        </Card>

        {/* Translated Text */}
        <Card className="p-4 border-primary/50">
          <div className="space-y-2">
            <div className="flex items-center justify-between">
              <span className="text-xs font-medium text-primary">
                Translation
              </span>
              <Button
                size="sm"
                variant="outline"
                onClick={handleCopy}
                disabled={locked}
                className="gap-2"
              >
                {copied ? (
                  <>
                    <Check className="h-3 w-3" />
                    Copied
                  </>
                ) : (
                  <>
                    <Copy className="h-3 w-3" />
                    Copy
                  </>
                )}
              </Button>
            </div>
            <p className="text-base font-medium">{result.translated_text}</p>
          </div>
        </Card>

        {/* Stats */}
        <div className="flex items-center justify-between text-xs text-muted-foreground">
          <span>Translation time: {result.duration_ms}ms</span>
          {result.error_message && (
            <span className="text-destructive">{result.error_message}</span>
          )}
        </div>
      </div>
    </div>
  );
}
