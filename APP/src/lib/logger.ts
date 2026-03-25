/**
 * Logger System for AutoTrans
 * 
 * Provides conditional logging based on environment:
 * - Development: Full debug logs with detailed information
 * - Production: Only errors to reduce overhead
 * 
 * Usage:
 * ```typescript
 * import { logger } from '@/lib/logger';
 * 
 * logger.debug('User action', { action: 'translate', text: 'hello' });
 * logger.info('Translation complete');
 * logger.warn('API slow response', { duration: 5000 });
 * logger.error('Translation failed', error);
 * 
 * logger.group('Translation Flow', () => {
 *   logger.debug('Step 1: Capture text');
 *   logger.debug('Step 2: Call API');
 * });
 * 
 * const endTimer = logger.time('API call');
 * // ... do work
 * endTimer(); // Logs duration
 * ```
 */

const IS_DEV = import.meta.env.DEV;

export type LogLevel = 'debug' | 'info' | 'warn' | 'error';

export interface LogData {
  [key: string]: any;
}

/**
 * Logger class with conditional logging based on environment
 */
class Logger {
  private enabled: boolean;
  private level: LogLevel;
  
  constructor(level: LogLevel = IS_DEV ? 'debug' : 'error') {
    this.enabled = IS_DEV;
    this.level = level;
  }
  
  /**
   * Debug level logging - only in development
   * Use for detailed diagnostic information
   */
  debug(message: string, data?: LogData) {
    if (!this.enabled || this.level !== 'debug') return;
    console.log(`🔍 [DEBUG] ${message}`, data !== undefined ? data : '');
  }
  
  /**
   * Info level logging - only in development
   * Use for general informational messages
   */
  info(message: string, data?: LogData) {
    if (!this.enabled) return;
    console.log(`ℹ️  [INFO] ${message}`, data !== undefined ? data : '');
  }
  
  /**
   * Warning level logging - only in development
   * Use for potentially harmful situations
   */
  warn(message: string, data?: LogData) {
    if (!this.enabled) return;
    console.warn(`⚠️  [WARN] ${message}`, data !== undefined ? data : '');
  }
  
  /**
   * Error level logging - ALWAYS logged (dev + production)
   * Use for error events that need attention
   */
  error(message: string, error?: unknown) {
    const errorMsg = error instanceof Error 
      ? error.message 
      : error !== undefined ? String(error) : '';
    console.error(`❌ [ERROR] ${message}`, errorMsg);
  }
  
  /**
   * Group logs together for better readability
   * Collapsed by default in browser console
   */
  group(title: string, fn: () => void) {
    if (!this.enabled) return fn();
    console.group(`📦 ${title}`);
    try {
      fn();
    } finally {
      console.groupEnd();
    }
  }
  
  /**
   * Timer utility to measure execution time
   * Returns a function to call when done
   * 
   * @example
   * const endTimer = logger.time('API call');
   * await fetchData();
   * endTimer(); // Logs: ⏱️ API call took 245ms
   */
  time(label: string): () => void {
    if (!this.enabled) return () => {};
    const start = Date.now();
    return () => {
      const duration = Date.now() - start;
      this.debug(`⏱️  ${label} took ${duration}ms`);
    };
  }
  
  /**
   * Log with custom emoji/prefix
   */
  custom(emoji: string, message: string, data?: LogData) {
    if (!this.enabled) return;
    console.log(`${emoji} ${message}`, data !== undefined ? data : '');
  }
}

/**
 * Default logger instance for the application
 */
export const logger = new Logger();

/**
 * Create a custom logger with specific log level
 * Useful for testing or specific modules
 */
export const createLogger = (level?: LogLevel) => new Logger(level);
