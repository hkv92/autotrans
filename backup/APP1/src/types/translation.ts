export interface TranslationResult {
  original_text: string;
  translated_text: string;
  detected_language: string;
  source_language: string;
  target_language: string;
  smart_routing: boolean;
  is_success: boolean;
  error_message: string | null;
  duration_ms: number;
}
