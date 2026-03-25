// Che do dich: mot chieu hoac hai chieu
export type TranslationMode = 'one_way' | 'two_way';

// Keyboard shortcut binding
export interface ShortcutBinding {
  id: string;
  name: string;
  description: string;
  defaultBinding: string;
  currentBinding: string;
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
  isDefault: boolean;
}

export interface Settings {
  primaryLanguage: string;
  secondaryLanguage: string;
  translateShortcut: string;
  replaceShortcut: string;
  autoCloseSeconds: number;
  rememberPosition: boolean;
  popupLeft: number;
  popupTop: number;
  popupWidth: number;
  popupHeight: number;
  pinned: boolean;
  locked: boolean;
  googleTranslateEndpoint: string;
  requestTimeoutMs: number;
  appVersion: string;
  autostart: boolean;

  // Voice-to-Text settings
  voice?: VoiceConfig;

  // Voice overlay position (distance from bottom of screen in pixels)
  voiceOverlayBottomOffset?: number;

  // Keyboard shortcuts (replaces translateShortcut, replaceShortcut)
  bindings?: Record<string, ShortcutBinding>;
}
