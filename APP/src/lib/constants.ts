/**
 * Hang so dung chung cho giao dien.
 */

export const TIMING = {
  /** Do tre (ms) truoc khi tu dong luu cai dat, gop cac thay doi lien tiep */
  SETTINGS_SAVE_DEBOUNCE: 500,
} as const;

/** Gia tri du phong khi khong doc duoc cai dat tu backend */
export const DEFAULT_SETTINGS = {
  primaryLanguage: 'vi',
  secondaryLanguage: 'en',
  autoCloseSeconds: 30,
  locked: true,
  pinned: true,
} as const;
