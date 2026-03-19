import { invoke } from '@tauri-apps/api/core';
import { emit, listen } from '@tauri-apps/api/event';
import type {
  SonioxConfig,
  SonioxError,
  SonioxErrorType,
  SonioxResponse,
  SonioxStatus,
  SonioxToken,
} from './types';
import { TokenAccumulator } from './TokenAccumulator';

const SONIOX_ENDPOINT = 'wss://stt-rt.soniox.com/transcribe-websocket';
/** Max chunk size when sending batch audio (64 KB) */
const BATCH_CHUNK_SIZE = 65536;

/** Classify WS close code into error type */
function classifyError(code: number): SonioxErrorType {
  if (code === 1000) return 'normal';
  if (code === 1006 || code === 408) return 'transient';
  if (code === 4001 || code === 4002 || code === 4003 || code === 4029) return 'permanent';
  return 'transient'; // safe default
}

export type SonioxStatusCallback = (status: SonioxStatus) => void;
export type SonioxTokenCallback = (tokens: SonioxToken[]) => void;
export type SonioxErrorCallback = (error: SonioxError) => void;
export type SonioxDoneCallback = (hasText: boolean) => void;

/**
 * Soniox WebSocket client for Handy — Batch mode.
 *
 * Audio is recorded entirely in Rust.  After the user stops recording,
 * Rust emits `soniox-audio-ready` with the full PCM buffer.  This client
 * then opens a WS, sends config + all audio + empty-buffer, and waits
 * for Soniox to return tokens.
 */
export class SonioxClient {
  private ws: WebSocket | null = null;
  private config: SonioxConfig | null = null;
  private intentionalClose = false;
  private cancelUnlisten: (() => void) | null = null;

  readonly accumulator = new TokenAccumulator();

  // Callbacks
  onStatus: SonioxStatusCallback | null = null;
  onTokens: SonioxTokenCallback | null = null;
  onError: SonioxErrorCallback | null = null;
  onDone: SonioxDoneCallback | null = null;

  private _status: SonioxStatus = 'idle';

  get status(): SonioxStatus {
    return this._status;
  }

  /**
   * Prepare for a new session (called on soniox-start).
   * Just stores config and sets up cancel listener — no WS yet.
   */
  async prepare(config: SonioxConfig): Promise<void> {
    console.log('[SonioxClient] prepare() called, current status:', this._status);
    if (this._status !== 'idle' && this._status !== 'done' && this._status !== 'error') {
      console.log('[SonioxClient] Already active, force-closing previous session');
      this.forceClose();
    }

    this.config = config;
    this.intentionalClose = false;
    this.accumulator.reset();

    this.cancelUnlisten = await listen('soniox-cancel', () => {
      console.log('[SonioxClient] Received soniox-cancel event');
      this.forceClose();
    });

    this.setStatus('streaming'); // UI shows "recording" state
    console.log('[SonioxClient] Prepared — waiting for audio data');
  }

  /**
   * Send a complete PCM audio buffer to Soniox in batch mode.
   * Opens WS → sends config → chunks all audio → sends empty buffer → waits for tokens.
   */
  async sendBatch(pcmData: Uint8Array): Promise<void> {
    if (!this.config) {
      console.error('[SonioxClient] sendBatch() — no config');
      return;
    }
    if (this.intentionalClose) {
      console.log('[SonioxClient] sendBatch() — cancelled, skipping');
      return;
    }

    console.log('[SonioxClient] sendBatch() — pcmData size:', pcmData.byteLength);
    this.setStatus('connecting');
    this.emitSonioxStatus('connecting', false);

    let ws: WebSocket;
    try {
      ws = new WebSocket(SONIOX_ENDPOINT);
    } catch (e) {
      console.error('[SonioxClient] sendBatch() — WebSocket constructor failed:', e);
      this.setStatus('error');
      this.onError?.({ code: 0, reason: 'Failed to create WebSocket', type: 'transient' });
      this.emitSonioxStatus('error', false);
      this.cleanup();
      return;
    }

    ws.binaryType = 'arraybuffer';

    ws.onopen = () => {
      console.log('[SonioxClient] WS onopen — sending config + batch audio');
      const configMsg: Record<string, unknown> = {
        api_key: this.config!.apiKey,
        model: 'stt-rt-v4',
        audio_format: 'pcm_s16le',
        sample_rate: 16000,
        num_channels: 1,
        enable_endpoint_detection: true,
        max_endpoint_delay_ms: 3000,
      };

      // Build language_hints array
      const languageHints: string[] = [];
      if (this.config!.sourceLanguage && this.config!.sourceLanguage !== 'auto') {
        languageHints.push(this.config!.sourceLanguage);
      }
      if (this.config!.targetLanguage) {
        languageHints.push(this.config!.targetLanguage);
        configMsg.translation = {
          type: 'one_way',
          target_language: this.config!.targetLanguage,
        };
      }
      if (languageHints.length > 0) {
        configMsg.language_hints = languageHints;
      }

      ws.send(JSON.stringify(configMsg));

      // Send audio in chunks to avoid WS frame size limits
      let offset = 0;
      let chunkNum = 0;
      while (offset < pcmData.byteLength) {
        const end = Math.min(offset + BATCH_CHUNK_SIZE, pcmData.byteLength);
        ws.send(pcmData.slice(offset, end));
        chunkNum++;
        offset = end;
      }
      console.log('[SonioxClient] Sent', chunkNum, 'audio chunks, total bytes:', pcmData.byteLength);

      // Signal end-of-audio — Soniox expects an empty TEXT frame (not binary)
      ws.send('');
      console.log('[SonioxClient] Sent empty string (end-of-audio)');

      this.ws = ws;
      this.setStatus('streaming');
      this.emitSonioxStatus('streaming', false);
    };

    ws.onmessage = (event: MessageEvent) => {
      try {
        const data = JSON.parse(event.data as string) as SonioxResponse;

        if (data.error_code) {
          console.error('[SonioxClient] WS API error:', data.error_code, data.error_message);
          this.handleApiError(data);
          return;
        }

        if (data.tokens && data.tokens.length > 0) {
          const tokenTexts = data.tokens.map((t) => t.text).join('');
          console.log('[SonioxClient] tokens:', data.tokens.length,
            ', preview:', tokenTexts.substring(0, 80),
            ', finished:', data.finished ?? false);

          this.accumulator.processTokens(data.tokens);
          this.onTokens?.(data.tokens);
        }

        // Primary signal: server sends finished=true when session is complete (official docs)
        if (data.finished) {
          console.log('[SonioxClient] finished=true received',
            ', final_audio_proc_ms:', data.final_audio_proc_ms,
            ', total_audio_proc_ms:', data.total_audio_proc_ms);
          this.finishSession();
          return;
        }

        // Fallback: <end> token (undocumented legacy behavior)
        if (data.tokens?.some((t) => t.text === '<end>' && t.is_final)) {
          console.log('[SonioxClient] <end> token received (fallback)');
          this.finishSession();
        }
      } catch (e) {
        console.error('[SonioxClient] WS onmessage parse error:', e);
      }
    };

    ws.onerror = (event) => {
      console.error('[SonioxClient] WS onerror:', event);
    };

    ws.onclose = (event: CloseEvent) => {
      console.log('[SonioxClient] WS onclose — code:', event.code, ', reason:', event.reason);
      if (this.ws !== ws) return;
      this.ws = null;

      if (this.intentionalClose) return;

      // If already done (via finished=true or <end>), skip — onmessage already handled it
      if (this._status === 'done') return;

      const errorType = classifyError(event.code);
      if (errorType === 'normal') {
        // Fallback: normal close (1000) without finished signal
        console.log('[SonioxClient] Normal close without finished signal — treating as done');
        this.finishSession();
      } else {
        // In batch mode we don't reconnect — the audio is already gone
        this.setStatus('error');
        this.onError?.({
          code: event.code,
          reason: event.reason || 'Connection lost',
          type: errorType,
        });
        this.emitSonioxStatus('error', false);
        this.cleanup();
      }
    };
  }

  /** Force close — cancel everything, discard text */
  forceClose(): void {
    console.log('[SonioxClient] forceClose(), status:', this._status);
    if ((this._status === 'idle' || this._status === 'done') && !this.ws) return;

    this.intentionalClose = true;
    this.accumulator.discard();

    if (this.ws) {
      try { this.ws.close(1000, 'Cancelled'); } catch { /* ignore */ }
      this.ws = null;
    }

    this.setStatus('cancelled');
    this.emitSonioxStatus('cancelled', false);
    this.onDone?.(false);
    this.cleanup();
  }

  // ─── Internal ──────────────────────────────────────────

  private handleApiError(data: SonioxResponse): void {
    const code = data.error_code ?? 0;
    const reason = data.error_message ?? 'Unknown API error';
    console.error('[SonioxClient] handleApiError — code:', code, ', reason:', reason);

    this.setStatus('error');
    this.onError?.({ code, reason, type: code === 408 ? 'transient' : 'permanent' });
    this.emitSonioxStatus('error', false);
    this.cleanup();
  }

  private setStatus(status: SonioxStatus): void {
    const prev = this._status;
    this._status = status;
    console.log('[SonioxClient] setStatus:', prev, '→', status);
    this.onStatus?.(status);
  }

  private emitSonioxStatus(status: SonioxStatus, hasText: boolean): void {
    emit('soniox-status', { status, hasText }).catch((e) => {
      console.error('[SonioxClient] emitSonioxStatus failed:', e);
    });
  }

  private cleanup(): void {
    console.log('[SonioxClient] cleanup()');
    if (this.cancelUnlisten) {
      this.cancelUnlisten();
      this.cancelUnlisten = null;
    }
    this.config = null;
  }

  /** Complete session — paste text + notify listeners */
  private finishSession(): void {
    if (this._status === 'done') return; // guard: avoid double call

    const result = this.accumulator.getResult();
    const hasText = this.accumulator.hasText();
    console.log('[SonioxClient] finishSession — hasText:', hasText,
      ', original:', result.original.length,
      ', translation:', (result.translation || '').length);

    this.setStatus('done');
    this.emitSonioxStatus('done', hasText);
    this.onDone?.(hasText);

    if (hasText) {
      const pasteText = result.translation || result.original;
      invoke('paste_soniox_result', { text: pasteText }).catch((e) => {
        console.error('[SonioxClient] paste failed:', e);
      });
      invoke('save_soniox_history', {
        originalText: result.original,
        translatedText: result.translation || null,
      }).catch((e) => {
        console.error('[SonioxClient] save_history failed:', e);
      });
    }

    this.cleanup();
  }
}
