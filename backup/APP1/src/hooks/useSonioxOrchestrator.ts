import { useEffect, useRef } from 'react';
import { listen } from '@tauri-apps/api/event';
import { toast } from 'sonner';
import { useTranslation } from 'react-i18next';
import { SonioxClient } from '@/lib/soniox/SonioxClient';
import type { SonioxConfig, SonioxError } from '@/lib/soniox/types';
import { useSettingsStore } from '@/stores/settingsStore';

/**
 * Orchestrator hook: bridges Rust coordinator events to SonioxClient (batch mode).
 * - Listens `soniox-start` → reads settings → SonioxClient.prepare(config)
 * - Listens `soniox-audio-ready` → receives PCM bytes → SonioxClient.sendBatch(pcm)
 * - Shows toast on errors
 */
export function useSonioxOrchestrator(): void {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;
  const clientRef = useRef<SonioxClient | null>(null);

  const getClient = (): SonioxClient => {
    if (!clientRef.current) {
      console.log('[SonioxOrchestrator] Creating new SonioxClient singleton');
      clientRef.current = new SonioxClient();
    }
    return clientRef.current;
  };

  useEffect(() => {
    console.log('[SonioxOrchestrator] useEffect mounting — setting up listeners');
    const client = getClient();

    // Wire up error callback → toast
    client.onError = (error: SonioxError) => {
      console.warn('[SonioxOrchestrator] onError:', error);
      if (error.code === 4001 || error.code === 4002) {
        toast.error(tRef.current('errors.sonioxApiKeyInvalid'));
      } else {
        toast.error(tRef.current('errors.sonioxPermanentError', { reason: error.reason }));
      }
    };

    // Listen for soniox-start from Rust → prepare client with config
    const unlistenStart = listen('soniox-start', () => {
      console.log('[SonioxOrchestrator] Received soniox-start event');
      const settings = useSettingsStore.getState().settings;
      if (!settings) {
        console.error('[SonioxOrchestrator] No settings available');
        return;
      }

      const config: SonioxConfig = {
        apiKey: settings.soniox_api_key ?? '',
        sourceLanguage: settings.soniox_source_lang ?? 'auto',
        targetLanguage: settings.soniox_target_lang ?? '',
      };

      if (!config.apiKey) {
        console.error('[SonioxOrchestrator] No API key');
        toast.error(tRef.current('errors.sonioxApiKeyInvalid'));
        return;
      }

      console.log('[SonioxOrchestrator] Calling client.prepare()');
      client.prepare(config).catch((err) => {
        console.error('[SonioxOrchestrator] Failed to prepare:', err);
        toast.error(tRef.current('errors.sonioxConnectionFailed', { reason: String(err) }));
      });
    });

    // Listen for soniox-audio-ready from Rust → send batch PCM to Soniox
    const unlistenAudioReady = listen<number[]>('soniox-audio-ready', (event) => {
      console.log('[SonioxOrchestrator] Received soniox-audio-ready, payload size:', event.payload.length);
      const pcmData = new Uint8Array(event.payload);
      client.sendBatch(pcmData).catch((err) => {
        console.error('[SonioxOrchestrator] sendBatch failed:', err);
        toast.error(tRef.current('errors.sonioxConnectionFailed', { reason: String(err) }));
      });
    });

    return () => {
      console.log('[SonioxOrchestrator] useEffect cleanup — removing listeners');
      unlistenStart.then((fn) => fn());
      unlistenAudioReady.then((fn) => fn());
      client.onError = null;
      if (client.status !== 'idle' && client.status !== 'done') {
        console.log('[SonioxOrchestrator] Force closing active client on cleanup');
        client.forceClose();
      }
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);
}
