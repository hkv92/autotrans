/** Soniox WebSocket token from server response */
export interface SonioxToken {
  text: string;
  is_final: boolean;
  translation_status?: 'original' | 'translation';
  speaker?: number;
}

/** Soniox WebSocket server response */
export interface SonioxResponse {
  tokens?: SonioxToken[];
  error_code?: number;
  error_message?: string;
  /** true when session is complete (official Soniox signal) */
  finished?: boolean;
  final_audio_proc_ms?: number;
  total_audio_proc_ms?: number;
}

/** Config sent to Soniox WS on connect */
export interface SonioxConfig {
  apiKey: string;
  sourceLanguage: string; // "auto" or ISO 639-1
  targetLanguage: string; // "" = no translation, or ISO 639-1
}

/** Soniox connection status */
export type SonioxStatus =
  | 'idle'
  | 'connecting'
  | 'streaming'
  | 'closing'
  | 'done'
  | 'error'
  | 'cancelled';

/** Error classification */
export type SonioxErrorType = 'normal' | 'transient' | 'permanent';

/** Classified error */
export interface SonioxError {
  code: number;
  reason: string;
  type: SonioxErrorType;
}

/** Accumulated transcription result */
export interface SonioxResult {
  original: string;
  translation: string;
}

