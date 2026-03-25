// Che do dich: mot chieu hoac hai chieu
export type TranslationMode = 'one_way' | 'two_way';

// Keyboard shortcut binding
export interface ShortcutBinding {
  id: string;
  name: string;
  description: string;
  default_binding: string;
  current_binding: string;
}

export interface BindingResponse {
  success: boolean;
  binding: ShortcutBinding | null;
  error: string | null;
}

// Cau hinh Voice-to-Text
export interface VoiceConfig {
  soniox_api_key: string;
  selected_mic: string | null;
  language: string;
  translation_enabled: boolean;
  translation_mode: TranslationMode;
  target_language: string;
  push_to_talk?: boolean; // true = nhan giu, false = toggle (default)
}

// Thong tin thiet bi mic (matching Rust: chi co name va is_default)
export interface MicDevice {
  name: string;
  is_default: boolean;
}

export interface Settings {
  primary_language: string;
  secondary_language: string;
  translate_shortcut: string;
  replace_shortcut: string;
  auto_close_seconds: number;
  remember_position: boolean;
  popup_left: number;
  popup_top: number;
  popup_width: number;
  popup_height: number;
  pinned: boolean;
  locked: boolean;
  google_translate_endpoint: string;
  request_timeout_ms: number;
  app_version: string;
  autostart: boolean;

  // Voice-to-Text settings
  voice?: VoiceConfig;

  // Voice overlay position (distance from bottom of screen in pixels)
  voice_overlay_bottom_offset?: number;

  // Keyboard shortcuts (replaces translate_shortcut, replace_shortcut)
  bindings?: Record<string, ShortcutBinding>;
}
