import { createContext, useContext, ReactNode, useState, useEffect, useCallback, useRef } from 'react';
import { listen } from '@tauri-apps/api/event';
import type { Settings } from '../types/settings';
import { logger } from '@/lib/logger';
import { TIMING, DEFAULT_SETTINGS } from '@/lib/constants';
import { safeInvoke } from '@/lib/error-handler';

interface SettingsContextType {
  settings: Settings | null;
  isLoading: boolean;
  error: Error | null;
  refreshSettings: () => Promise<void>;
  updateSettings: (updates: Partial<Settings>) => Promise<void>;
  resetSettings: () => Promise<void>;
}

const SettingsContext = createContext<SettingsContextType | null>(null);

// Debounce timer for auto-save
let saveTimer: ReturnType<typeof setTimeout> | null = null;

export function SettingsProvider({ children }: { children: ReactNode }) {
  const [settings, setSettings] = useState<Settings | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<Error | null>(null);
  const mountedRef = useRef(true);

  const loadSettings = useCallback(async (showLoading = true) => {
    try {
      if (showLoading) {
        setIsLoading(true);
      }
      setError(null);

      const appSettings = await safeInvoke<Settings>(
        'get_settings',
        undefined,
        DEFAULT_SETTINGS as Settings
      );

      if (mountedRef.current) {
        setSettings(appSettings);
        logger.debug('Settings loaded', appSettings);
      }
    } catch (err) {
      const error = err instanceof Error ? err : new Error('Failed to load settings');
      if (mountedRef.current) {
        setError(error);
        logger.error('Failed to load settings:', error);
      }
    } finally {
      if (mountedRef.current && showLoading) {
        setIsLoading(false);
      }
    }
  }, []);

  const updateSettings = useCallback(async (updates: Partial<Settings>) => {
    if (!settings) {
      logger.warn('Cannot update settings - not loaded yet');
      return;
    }
    
    try {
      const updatedSettings = { ...settings, ...updates };
      
      // Update state immediately for UI responsiveness
      setSettings(updatedSettings);
      logger.debug('Settings state updated', updates);
      
      // Debounce auto-save to backend
      if (saveTimer) {
        clearTimeout(saveTimer);
        logger.debug('Cleared previous save timer');
      }
      
      saveTimer = setTimeout(async () => {
        logger.debug('Auto-saving settings to backend');
        
        const success = await safeInvoke<void>('save_settings', { settings: updatedSettings }, undefined)
          .then(() => true)
          .catch(() => false);
        
        if (success) {
          logger.info('Settings saved successfully');
        } else {
          logger.error('Failed to save settings');
          if (mountedRef.current) {
            setError(new Error('Failed to save settings'));
          }
        }
      }, TIMING.SETTINGS_SAVE_DEBOUNCE);
      
      logger.debug(`Save timer started (${TIMING.SETTINGS_SAVE_DEBOUNCE}ms)`);
    } catch (err) {
      logger.error('Failed to update settings:', err);
      throw err;
    }
  }, [settings]);

  const resetSettings = useCallback(async () => {
    try {
      setIsLoading(true);
      setError(null);
      
      const appSettings = await safeInvoke<Settings>(
        'reset_settings',
        undefined,
        DEFAULT_SETTINGS as Settings
      );
      
      if (mountedRef.current) {
        setSettings(appSettings);
        logger.info('Settings reset to defaults');
      }
    } catch (err) {
      const error = err instanceof Error ? err : new Error('Failed to reset settings');
      if (mountedRef.current) {
        setError(error);
        logger.error('Failed to reset settings:', error);
      }
    } finally {
      if (mountedRef.current) {
        setIsLoading(false);
      }
    }
  }, []);

  // Load settings on mount
  useEffect(() => {
    mountedRef.current = true;
    loadSettings();
    
    return () => {
      mountedRef.current = false;
      if (saveTimer) {
        clearTimeout(saveTimer);
      }
    };
  }, [loadSettings]);

  // Listen for settings changes from backend (e.g., tray menu, other windows)
  useEffect(() => {
    const unlistenSettings = listen('settings-changed', () => {
      logger.info('Settings changed event received, refreshing silently');
      loadSettings(false); // Don't show loading spinner
    });

    const unlistenHotkey = listen('hotkey-changed', () => {
      logger.info('Hotkey changed event received, refreshing settings silently');
      loadSettings(false); // Don't show loading spinner
    });

    const unlistenBinding = listen('binding-changed', () => {
      logger.info('Binding changed event received, refreshing settings silently');
      loadSettings(false); // Don't show loading spinner
    });

    return () => {
      Promise.all([unlistenSettings, unlistenHotkey, unlistenBinding]).then(unsubs => {
        unsubs.forEach(unsub => unsub());
      });
    };
  }, [loadSettings]);

  return (
    <SettingsContext.Provider
      value={{
        settings,
        isLoading,
        error,
        refreshSettings: loadSettings,
        updateSettings,
        resetSettings,
      }}
    >
      {children}
    </SettingsContext.Provider>
  );
}

export function useSettings() {
  const context = useContext(SettingsContext);
  if (!context) {
    throw new Error('useSettings must be used within a SettingsProvider');
  }
  return context;
}

// Helper hook for components that only need specific settings
export function useSetting<K extends keyof Settings>(
  key: K
): Settings[K] | undefined {
  const { settings } = useSettings();
  return settings?.[key];
}
