import type { SonioxResult, SonioxToken } from './types';

/**
 * Accumulates Soniox tokens into original + translation text.
 * Handles is_final segments and the <end> marker.
 */
export class TokenAccumulator {
  private original = '';
  private translation = '';
  private provisionalOriginal = '';
  private discarded = false;

  /** Process a batch of tokens from a single WS message */
  processTokens(tokens: SonioxToken[]): void {
    if (this.discarded) return;

    this.provisionalOriginal = '';

    for (const token of tokens) {
      if (token.text === '<end>') continue;

      const status = token.translation_status ?? 'original';

      if (status === 'original') {
        if (token.is_final) {
          this.original += token.text;
        } else {
          this.provisionalOriginal += token.text;
        }
      } else if (status === 'translation') {
        if (token.is_final) {
          this.translation += token.text;
        }
      }
    }
  }

  /** Get current accumulated result */
  getResult(): SonioxResult {
    return {
      original: this.original.trim(),
      translation: this.translation.trim(),
    };
  }

  /** Get provisional (non-final) original text */
  getProvisional(): string {
    return this.provisionalOriginal;
  }

  /** Whether there is any accumulated text */
  hasText(): boolean {
    return this.original.trim().length > 0 || this.translation.trim().length > 0;
  }

  /** Discard all accumulated text (on cancel) */
  discard(): void {
    this.discarded = true;
    this.original = '';
    this.translation = '';
    this.provisionalOriginal = '';
  }

  /** Reset for a new session */
  reset(): void {
    this.original = '';
    this.translation = '';
    this.provisionalOriginal = '';
    this.discarded = false;
  }
}

