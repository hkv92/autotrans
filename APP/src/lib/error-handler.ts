/**
 * Error Handling Utilities
 * 
 * Provides safe wrappers for Tauri API calls with fallbacks and error recovery.
 */

import { invoke } from "@tauri-apps/api/core";
import { logger } from "./logger";

/**
 * Custom application error class
 */
export class AppError extends Error {
  constructor(
    message: string,
    public code: string,
    public context?: any
  ) {
    super(message);
    this.name = 'AppError';
  }
}

/**
 * Safe invoke with fallback value
 * Catches errors and returns fallback instead of throwing
 * 
 * @example
 * const settings = await safeInvoke('get_settings', undefined, DEFAULT_SETTINGS);
 */
export async function safeInvoke<T>(
  command: string,
  args?: any,
  fallback?: T
): Promise<T> {
  try {
    logger.debug(`Invoking command: ${command}`, args);
    const result = await invoke<T>(command, args);
    logger.debug(`Command succeeded: ${command}`);
    return result;
  } catch (error) {
    logger.error(`Command failed: ${command}`, { error, args });
    
    if (fallback !== undefined) {
      logger.debug(`Using fallback for ${command}`, { fallback });
      return fallback;
    }
    
    // Re-throw as AppError with context
    throw new AppError(
      `Failed to execute ${command}`,
      'INVOKE_ERROR',
      { command, args, error }
    );
  }
}

/**
 * Safe emit event with error handling
 * Returns true if successful, false if failed
 * 
 * @example
 * const success = await safeEmit(window, 'my-event', data);
 * if (!success) {
 *   showErrorNotification('Failed to send event');
 * }
 */
export async function safeEmit(
  window: any,
  event: string,
  payload?: any
): Promise<boolean> {
  try {
    await window.emit(event, payload);
    logger.debug(`Event emitted: ${event}`);
    return true;
  } catch (error) {
    logger.error(`Failed to emit event: ${event}`, error);
    return false;
  }
}

/**
 * Retry an async operation with exponential backoff
 * 
 * @example
 * const data = await retryAsync(
 *   () => fetchData(),
 *   { maxAttempts: 3, delayMs: 1000 }
 * );
 */
export async function retryAsync<T>(
  fn: () => Promise<T>,
  options: {
    maxAttempts?: number;
    delayMs?: number;
    backoff?: number;
  } = {}
): Promise<T> {
  const { maxAttempts = 3, delayMs = 1000, backoff = 2 } = options;
  
  let lastError: any;
  let currentDelay = delayMs;
  
  for (let attempt = 1; attempt <= maxAttempts; attempt++) {
    try {
      logger.debug(`Attempt ${attempt}/${maxAttempts}`);
      return await fn();
    } catch (error) {
      lastError = error;
      logger.warn(`Attempt ${attempt} failed`, { error });
      
      if (attempt < maxAttempts) {
        logger.debug(`Retrying in ${currentDelay}ms...`);
        await new Promise(resolve => setTimeout(resolve, currentDelay));
        currentDelay *= backoff;
      }
    }
  }
  
  logger.error(`All ${maxAttempts} attempts failed`);
  throw lastError;
}

/**
 * Execute function with timeout
 * Throws error if operation takes too long
 */
export async function withTimeout<T>(
  fn: () => Promise<T>,
  timeoutMs: number,
  errorMessage: string = 'Operation timed out'
): Promise<T> {
  return Promise.race([
    fn(),
    new Promise<T>((_, reject) =>
      setTimeout(() => reject(new Error(errorMessage)), timeoutMs)
    )
  ]);
}

/**
 * Validate and clamp numeric value
 */
export function clamp(value: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, value));
}

/**
 * Parse integer with fallback
 */
export function parseIntSafe(value: string, fallback: number): number {
  const parsed = parseInt(value, 10);
  return isNaN(parsed) ? fallback : parsed;
}
