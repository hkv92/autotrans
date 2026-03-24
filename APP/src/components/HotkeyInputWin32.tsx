import React, { useCallback, useEffect, useState, useRef } from "react";
import { cn } from "@/lib/utils";
import { invoke } from "@tauri-apps/api/core";
import { listen, type UnlistenFn } from "@tauri-apps/api/event";

interface HotkeyInputWin32Props {
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  label?: string;
}

/**
 * Win32 Hotkey Input Component
 *
 * Integrated with VK Capture Service
 *
 * Supports:
 * - Single keys: F5, Space, A, Enter
 * - Combinations: Ctrl+T, Shift+F5, Alt+Space
 * - Double-press: Double Space, Double F5
 * - Special keys: Phím 173-183 (media keys) via VK Capture
 *
 * Unlike plugin-based HotkeyInput, this allows ANY key combination!
 *
 * VK Capture Flow:
 * 1. Click box → Start VK capture hook + pause hotkeys
 * 2. Press any key (including media keys)
 * 3. Backend emits "vk-key-captured" event
 * 4. Display captured key ("Phím XXX")
 * 5. Release key → Auto-save and stop VK capture
 */
export const HotkeyInputWin32 = React.memo(function HotkeyInputWin32({
  value,
  onChange,
  placeholder = "Nhấn phím...",
  label
}: HotkeyInputWin32Props) {
  const [isRecording, setIsRecording] = useState(false);
  const [keys, setKeys] = useState<Set<string>>(new Set());
  const [recordedKeys, setRecordedKeys] = useState<string[]>([]);
  const [readableName, setReadableName] = useState(""); // Readable name from VK capture
  const [lastKeyTime, setLastKeyTime] = useState(0);
  const [lastKey, setLastKey] = useState("");

  // Ref to store VK capture unlisten function
  const vkUnlistenRef = useRef<UnlistenFn | null>(null);
  const shortcutRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    if (!isRecording) return;

    let cleanup = false;

    const handleKeyDown = (e: KeyboardEvent) => {
      if (cleanup) return;
      if (e.repeat) return; // Ignore auto-repeat

      e.preventDefault();
      e.stopPropagation();

      // Handle Escape to cancel
      if (e.key === "Escape") {
        handleCancel();
        return;
      }

      const newKeys = new Set(keys);
      const newRecordedKeys = [...recordedKeys];
      const currentTime = Date.now();

      // Detect double-press (same key within 500ms)
      if (e.key === lastKey && currentTime - lastKeyTime < 500) {
        const doublePattern = `Double ${formatKeyName(e.key)}`;
        setRecordedKeys([doublePattern]);
        console.log("🔥 Double-press detected:", doublePattern);
        return;
      }

      // Update last key tracking
      setLastKey(e.key);
      setLastKeyTime(currentTime);

      // Add modifier keys
      if (e.ctrlKey || e.metaKey) {
        newKeys.add("Ctrl");
        if (!newRecordedKeys.includes("Ctrl")) newRecordedKeys.push("Ctrl");
      }
      if (e.shiftKey) {
        newKeys.add("Shift");
        if (!newRecordedKeys.includes("Shift")) newRecordedKeys.push("Shift");
      }
      if (e.altKey) {
        newKeys.add("Alt");
        if (!newRecordedKeys.includes("Alt")) newRecordedKeys.push("Alt");
      }

      // Add the actual key
      if (!["Control", "Shift", "Alt", "Meta"].includes(e.key)) {
        const keyName = formatKeyName(e.key);
        newKeys.add(keyName);
        if (!newRecordedKeys.includes(keyName)) newRecordedKeys.push(keyName);
      }

      setKeys(newKeys);
      setRecordedKeys(newRecordedKeys);
    };

    const handleKeyUp = async (e: KeyboardEvent) => {
      if (cleanup) return;
      e.preventDefault();
      e.stopPropagation();

      const keyName = formatKeyName(e.key);
      const normalizedKeyName = ["Control", "Meta"].includes(e.key) ? "Ctrl" : keyName;

      // Remove from currently pressed keys
      const updatedKeys = new Set(keys);
      updatedKeys.delete(normalizedKeyName);
      setKeys(updatedKeys);

      // If no keys are pressed anymore, commit the shortcut
      if (updatedKeys.size === 0 && recordedKeys.length > 0) {
        // Build shortcut string from recorded keys
        const modifiers = ["Ctrl", "Shift", "Alt"];
        const sortedKeys = recordedKeys.sort((a, b) => {
          const aIsModifier = modifiers.includes(a);
          const bIsModifier = modifiers.includes(b);
          if (aIsModifier && !bIsModifier) return -1;
          if (!aIsModifier && bIsModifier) return 1;
          return 0;
        });
        const newShortcut = sortedKeys.join("+");

        // Save the new shortcut
        onChange(newShortcut);

        // Stop VK capture and cleanup
        await stopRecording();
      }
    };

    const handleClickOutside = (e: MouseEvent) => {
      if (cleanup) return;
      if (shortcutRef.current && !shortcutRef.current.contains(e.target as Node)) {
        handleCancel();
      }
    };

    window.addEventListener("keydown", handleKeyDown);
    window.addEventListener("keyup", handleKeyUp);
    window.addEventListener("click", handleClickOutside);

    return () => {
      cleanup = true;
      window.removeEventListener("keydown", handleKeyDown);
      window.removeEventListener("keyup", handleKeyUp);
      window.removeEventListener("click", handleClickOutside);
    };
  }, [isRecording, keys, recordedKeys, lastKey, lastKeyTime, onChange]);

  // Format key name for display
  const formatKeyName = (key: string): string => {
    // Function keys
    if (key.startsWith("F") && key.length <= 3) return key.toUpperCase();

    // Special keys
    const specialKeys: Record<string, string> = {
      " ": "Space",
      "Enter": "Enter",
      "Tab": "Tab",
      "Backspace": "Backspace",
      "Delete": "Delete",
      "Insert": "Insert",
      "Home": "Home",
      "End": "End",
      "PageUp": "PageUp",
      "PageDown": "PageDown",
      "ArrowUp": "Up",
      "ArrowDown": "Down",
      "ArrowLeft": "Left",
      "ArrowRight": "Right",
      "Escape": "Esc",
      "CapsLock": "CapsLock",
      "NumLock": "NumLock",
      "ScrollLock": "ScrollLock",
      "PrintScreen": "PrintScreen",
      "Pause": "Pause",
    };

    if (specialKeys[key]) return specialKeys[key];

    // Letters and numbers
    if (key.length === 1) return key.toUpperCase();

    return key;
  };

  const startRecording = useCallback(async () => {
    if (isRecording) return;

    // Pause hotkeys để tránh trigger khi đang edit
    try {
      await invoke("pause_win32_hotkeys");
      console.log("🛑 Paused Win32 hotkeys for editing");
    } catch (error) {
      console.error("Failed to pause hotkeys:", error);
    }

    // Start VK capture
    try {
      await invoke("start_vk_capture");
      console.log("🔑 Started VK capture");

      // Listen for VK events
      const unlisten = await listen<{
        vk_code: number;
        key_name: string;
        readable_name: string;
        timestamp: number;
      }>("vk-key-captured", (event) => {
        const { key_name, readable_name } = event.payload;
        console.log(`🔑 VK captured: ${key_name} (${readable_name})`);

        setRecordedKeys([key_name]); // "Phím 173"
        setReadableName(readable_name); // "Volume Mute"
      });

      vkUnlistenRef.current = unlisten;
    } catch (error) {
      console.error("Failed to start VK capture:", error);
    }

    setIsRecording(true);
    setKeys(new Set());
    setRecordedKeys([]);
    setReadableName("");
    setLastKey("");
    setLastKeyTime(0);
  }, [isRecording]);

  const stopRecording = useCallback(async () => {
    // Stop VK capture and cleanup listener
    if (vkUnlistenRef.current) {
      vkUnlistenRef.current();
      vkUnlistenRef.current = null;
    }

    try {
      await invoke("stop_vk_capture");
      console.log("🔑 Stopped VK capture");
    } catch (error) {
      console.error("Failed to stop VK capture:", error);
    }

    // Resume hotkeys
    try {
      await invoke("resume_win32_hotkeys");
      console.log("▶️  Resumed Win32 hotkeys");
    } catch (error) {
      console.error("Failed to resume hotkeys:", error);
    }

    setIsRecording(false);
    setKeys(new Set());
    setRecordedKeys([]);
    setReadableName("");
    setLastKey("");
    setLastKeyTime(0);
  }, []);

  const handleCancel = useCallback(async () => {
    await stopRecording();
  }, [stopRecording]);

  // Format current keys being recorded
  const formatCurrentKeys = (): string => {
    if (recordedKeys.length === 0) return placeholder;
    return recordedKeys.join(" + ");
  };

  // Format display value
  const displayValue = value || placeholder;

  return (
    <div className="flex flex-col gap-1">
      <div className="grid grid-cols-[130px_180px] gap-x-2 items-center">
        {label && (
          <label className="text-xs font-medium">{label}</label>
        )}
        <div
          ref={shortcutRef}
          className={cn(
            "flex-1 rounded-md border px-2 py-0 text-xs h-[24px] flex items-center font-mono cursor-pointer transition-colors",
            isRecording
              ? "border-primary bg-primary/30 font-semibold"
              : "border-input bg-background hover:bg-primary/10 hover:border-primary"
          )}
          onClick={startRecording}
        >
          {isRecording ? (
            <span className={cn(recordedKeys.length === 0 && "text-muted-foreground")}>
              {formatCurrentKeys()}
            </span>
          ) : (
            displayValue
          )}
        </div>
      </div>
      {/* VK Capture indicator and readable name */}
      {isRecording && (
        <div className="flex items-center justify-end gap-2 text-xs text-muted-foreground">
          <div className="flex items-center gap-1">
            <span className="text-green-500">●</span>
            <span>VK Capture Active</span>
          </div>
          {readableName && (
            <span className="text-blue-500">({readableName})</span>
          )}
        </div>
      )}
    </div>
  );
});
