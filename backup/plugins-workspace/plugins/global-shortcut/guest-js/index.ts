// Copyright 2019-2023 Tauri Programme within The Commons Conservancy
// SPDX-License-Identifier: Apache-2.0
// SPDX-License-Identifier: MIT

/**
 * Register global shortcuts.
 *
 * @module
 */

import { invoke, Channel } from '@tauri-apps/api/core'

export interface ShortcutEvent {
  shortcut: string
  id: number
  state: 'Released' | 'Pressed'
}

export type ShortcutHandler = (event: ShortcutEvent) => void

/**
 * Register a global shortcut or a list of shortcuts.
 *
 * The handler is called when any of the registered shortcuts are pressed by the user.
 *
 * If the shortcut is already taken by another application, the handler will not be triggered.
 * Make sure the shortcut is as unique as possible while still taking user experience into consideration.
 *
 * Supported formats:
 * - Combinations: "Ctrl+T", "Alt+F5", "CommandOrControl+Shift+C"
 * - Single keys: "F5", "Space", "Delete", "A"
 * - Media keys: "AudioVolumeUp", "MediaPlayPause", "AudioVolumeMute"
 * - VK codes: "Phím 173", "Phím 174" (Vietnamese format for special keys)
 *
 * @example
 * ```typescript
 * import { register } from '@tauri-apps/plugin-global-shortcut';
 *
 * // Register a combination hotkey
 * await register('CommandOrControl+Shift+C', (event) => {
 *   if (event.state === "Pressed") {
 *       console.log('Combination shortcut triggered');
 *   }
 * });
 *
 * // Register a single key
 * await register('F5', (event) => {
 *   if (event.state === "Pressed") {
 *       console.log('F5 pressed');
 *   }
 * });
 *
 * // Register a media key
 * await register('AudioVolumeUp', (event) => {
 *   if (event.state === "Pressed") {
 *       console.log('Volume Up pressed');
 *   }
 * });
 *
 * // Register a VK code (Vietnamese format)
 * await register('Phím 173', (event) => {
 *   if (event.state === "Pressed") {
 *       console.log('Volume Mute (VK 173) pressed');
 *   }
 * });
 *
 * // Register multiple hotkeys at once
 * await register(['CommandOrControl+Shift+C', 'F5', 'AudioVolumeUp'], (event) => {
 *   console.log(`Shortcut ${event.shortcut} triggered`);
 * });
 * ```
 *
 * @param shortcut Shortcut definition. Can be:
 *   - Combination: modifiers and key separated by "+" (e.g., "Ctrl+T")
 *   - Single key: just the key name (e.g., "F5", "Space")
 *   - Media key: media key name (e.g., "AudioVolumeUp")
 *   - VK code: "Phím XXX" format (e.g., "Phím 173")
 * @param handler Shortcut handler callback - takes the triggered shortcut as argument
 *
 * @since 2.0.0
 */
async function register(
  shortcuts: string | string[],
  handler: ShortcutHandler
): Promise<void> {
  const h = new Channel<ShortcutEvent>()
  h.onmessage = handler

  return await invoke('plugin:global-shortcut|register', {
    shortcuts: Array.isArray(shortcuts) ? shortcuts : [shortcuts],
    handler: h
  })
}

/**
 * Unregister a global shortcut or a list of shortcuts.
 *
 * @example
 * ```typescript
 * import { unregister } from '@tauri-apps/plugin-global-shortcut';
 *
 * // unregister a single hotkey
 * await unregister('CmdOrControl+Space');
 *
 * // or unregister multiple hotkeys at the same time
 * await unregister(['CmdOrControl+Space', 'Alt+A']);
 * ```
 *
 * @param shortcut shortcut definition (modifiers and key separated by "+" e.g. CmdOrControl+Q), also accepts a list of shortcuts
 *
 * @since 2.0.0
 */
async function unregister(shortcuts: string | string[]): Promise<void> {
  return await invoke('plugin:global-shortcut|unregister', {
    shortcuts: Array.isArray(shortcuts) ? shortcuts : [shortcuts]
  })
}

/**
 * Unregister all global shortcuts.
 *
 * @example
 * ```typescript
 * import { unregisterAll } from '@tauri-apps/plugin-global-shortcut';
 * await unregisterAll();
 * ```
 * @since 2.0.0
 */
async function unregisterAll(): Promise<void> {
  return await invoke('plugin:global-shortcut|unregister_all', {})
}

/**
 * Determines whether the given shortcut is registered by this application or not.
 *
 * If the shortcut is registered by another application, it will still return `false`.
 *
 * @example
 * ```typescript
 * import { isRegistered } from '@tauri-apps/plugin-global-shortcut';
 * const isRegistered = await isRegistered('CommandOrControl+P');
 * ```
 *
 * @param shortcut shortcut definition, modifiers and key separated by "+" e.g. CmdOrControl+Q
 *
 * @since 2.0.0
 */
async function isRegistered(shortcut: string): Promise<boolean> {
  return await invoke('plugin:global-shortcut|is_registered', {
    shortcut
  })
}

export { register, unregister, unregisterAll, isRegistered }
