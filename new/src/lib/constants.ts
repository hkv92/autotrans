/**
 * Application Constants
 * 
 * Centralized configuration values to avoid magic numbers and improve maintainability.
 * All timing values are in milliseconds unless otherwise specified.
 */

/**
 * Timing constants for various operations
 */
export const TIMING = {
  /**
   * Time to wait for popup HTML/JS initialization after emit
   * Used in window.ts when emitting data to popup
   */
  POPUP_INIT_DELAY: 50,
  
  /**
   * Time to wait for popup reset after hide event
   * Used in window.ts when hiding popup before showing again
   */
  POPUP_RESET_DELAY: 50,
  
  /**
   * Debounce delay for settings auto-save (in milliseconds)
   * Used in useSettings.ts to batch rapid settings changes
   */
  SETTINGS_SAVE_DEBOUNCE: 500,
  
  /**
   * Timeout for waiting for popup-ready event (in milliseconds)
   * Future use: Event-driven timing implementation
   */
  POPUP_READY_TIMEOUT: 3000,
  
  /**
   * Delay after copy success before resetting icon (in milliseconds)
   * Used in popup to show check icon temporarily
   */
  COPY_SUCCESS_DISPLAY: 1000,
} as const;

/**
 * Popup window configuration
 */
export const POPUP = {
  /**
   * Default popup window dimensions
   */
  DEFAULT_WIDTH: 300,
  DEFAULT_HEIGHT: 100,
  
  /**
   * Minimum popup dimensions (prevent crash only)
   * NOTE: These values are synced with backend validation in settings.rs
   * NO MAXIMUM LIMIT - user has full control
   */
  MIN_WIDTH: 50,   // Lowered from 100 - allow very small popup
  MIN_HEIGHT: 50,  // Lowered from 100 - allow very small popup
  // MAX removed - no upper limit
  
  /**
   * Auto-close timer limits (in seconds, not milliseconds!)
   * 0 = disabled, 1-999 = seconds until auto-close
   */
  MIN_AUTO_CLOSE_SECONDS: 0,
  MAX_AUTO_CLOSE_SECONDS: 999,
} as const;

/**
 * Logging configuration
 */
export const LOGGING = {
  /**
   * Whether logging is enabled
   * In production, only errors are logged
   */
  ENABLED: import.meta.env.DEV,
  
  /**
   * Default log level
   * 'debug' in development, 'error' in production
   */
  LEVEL: (import.meta.env.DEV ? 'debug' : 'error') as 'debug' | 'error',
} as const;

/**
 * Translation API configuration
 */
export const TRANSLATION = {
  /**
   * Default translation API endpoint (Google Translate)
   */
  DEFAULT_ENDPOINT: 'https://translate.googleapis.com/translate_a/single',
  
  /**
   * Request timeout in milliseconds
   */
  DEFAULT_TIMEOUT_MS: 30000,
} as const;

/**
 * Hotkey configuration
 */
export const HOTKEYS = {
  /**
   * Default hotkey for translate action
   */
  DEFAULT_TRANSLATE: 'Ctrl+Shift+T',
  
  /**
   * Default hotkey for replace action
   */
  DEFAULT_REPLACE: 'Ctrl+Shift+R',
} as const;

/**
 * UI Animation durations (in milliseconds)
 */
export const ANIMATION = {
  /**
   * Popup fade-in animation duration
   */
  POPUP_FADE_IN: 150,
  
  /**
   * Popup fade-out animation duration
   */
  POPUP_FADE_OUT: 150,
} as const;

/**
 * Default settings values
 */
export const DEFAULT_SETTINGS = {
  primary_language: 'vi',
  secondary_language: 'en',
  auto_close_seconds: 0,
  locked: true,
  pinned: true,  // Already true - consistent with backend
  use_win32_hotkeys: false,
} as const;
