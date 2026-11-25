/**
 * Error Handling Utilities
 *
 * Safe wrapper for Tauri invoke calls with fallback values.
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
    public context?: unknown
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
  args?: unknown,
  fallback?: T
): Promise<T> {
  try {
    logger.debug(`Invoking command: ${command}`, args as Record<string, unknown>);
    const result = await invoke<T>(command, args as Record<string, unknown>);
    logger.debug(`Command succeeded: ${command}`);
    return result;
  } catch (error) {
    logger.error(`Command failed: ${command}`, { error, args });

    if (fallback !== undefined) {
      logger.debug(`Using fallback for ${command}`, { fallback });
      return fallback;
    }

    throw new AppError(
      `Failed to execute ${command}`,
      'INVOKE_ERROR',
      { command, args, error }
    );
  }
}
