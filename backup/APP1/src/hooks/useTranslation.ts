import { useState, useCallback } from "react";
import { invoke } from "@tauri-apps/api/core";
import { TranslationResult } from "@/types/translation";

export function useTranslation() {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Translate text with specified languages
  const translate = useCallback(
    async (
      text: string,
      fromLang: string,
      toLang: string,
      endpoint: string = "https://translate.googleapis.com/translate_a/single",
      timeoutMs: number = 10000
    ): Promise<string | null> => {
      setLoading(true);
      setError(null);
      try {
        const result = await invoke<string>("translate_text", {
          text,
          fromLang,
          toLang,
          endpoint,
          timeoutMs,
        });
        return result;
      } catch (err) {
        setError(err as string);
        return null;
      } finally {
        setLoading(false);
      }
    },
    []
  );

  // Detect language
  const detectLanguage = useCallback(
    async (
      text: string,
      endpoint: string = "https://translate.googleapis.com/translate_a/single",
      timeoutMs: number = 10000
    ): Promise<string | null> => {
      setLoading(true);
      setError(null);
      try {
        const lang = await invoke<string>("detect_language", {
          text,
          endpoint,
          timeoutMs,
        });
        return lang;
      } catch (err) {
        setError(err as string);
        return null;
      } finally {
        setLoading(false);
      }
    },
    []
  );

  // Smart translate - auto routing
  const translateSmart = useCallback(
    async (
      text: string,
      primaryLanguage: string,
      secondaryLanguage: string,
      endpoint: string = "https://translate.googleapis.com/translate_a/single",
      timeoutMs: number = 10000
    ): Promise<TranslationResult | null> => {
      setLoading(true);
      setError(null);
      try {
        const result = await invoke<TranslationResult>("translate_smart", {
          text,
          primaryLanguage,
          secondaryLanguage,
          endpoint,
          timeoutMs,
        });
        return result;
      } catch (err) {
        setError(err as string);
        return null;
      } finally {
        setLoading(false);
      }
    },
    []
  );

  return {
    loading,
    error,
    translate,
    detectLanguage,
    translateSmart,
  };
}
