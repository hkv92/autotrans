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
  
  // Win32 hotkey settings (Windows-only)
  use_win32_hotkeys?: boolean;
  win32_translate_shortcut?: string;
  win32_replace_shortcut?: string;
}
