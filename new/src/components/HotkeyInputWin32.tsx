import { Check, Edit2, X, Info } from "lucide-react";
import React, { useCallback, useEffect, useState } from "react";
import { Button } from "./ui/button";
import { cn } from "@/lib/utils";
import { invoke } from "@tauri-apps/api/core";

interface HotkeyInputWin32Props {
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  label?: string;
}

/**
 * Win32 Hotkey Input Component
 * 
 * Supports:
 * - Single keys: F5, Space, A, Enter
 * - Combinations: Ctrl+T, Shift+F5, Alt+Space
 * - Double-press: Double Space, Double F5
 * - Special keys: Phím 173-183 (media keys)
 * 
 * Unlike plugin-based HotkeyInput, this allows ANY key combination!
 */
export const HotkeyInputWin32 = React.memo(function HotkeyInputWin32({ 
  value, 
  onChange, 
  placeholder = "Press any keys...",
  label
}: HotkeyInputWin32Props) {
  const [mode, setMode] = useState<"display" | "edit">("display");
  const [keys, setKeys] = useState<Set<string>>(new Set());
  const [pendingHotkey, setPendingHotkey] = useState("");
  const [lastKeyTime, setLastKeyTime] = useState(0);
  const [lastKey, setLastKey] = useState("");

  useEffect(() => {
    if (mode !== "edit") return;

    const handleKeyDown = (e: KeyboardEvent) => {
      e.preventDefault();
      e.stopPropagation();

      // Handle Escape to cancel
      if (e.key === "Escape") {
        handleCancel();
        return;
      }

      const newKeys = new Set(keys);
      const currentTime = Date.now();

      // Detect double-press (same key within 500ms)
      if (e.key === lastKey && currentTime - lastKeyTime < 500) {
        const doublePattern = `Double ${formatKeyName(e.key)}`;
        setPendingHotkey(doublePattern);
        console.log("🔥 Double-press detected:", doublePattern);
        return;
      }

      // Update last key tracking
      setLastKey(e.key);
      setLastKeyTime(currentTime);

      // Add modifier keys
      if (e.ctrlKey || e.metaKey) newKeys.add("Ctrl");
      if (e.shiftKey) newKeys.add("Shift");
      if (e.altKey) newKeys.add("Alt");

      // Add the actual key
      if (!["Control", "Shift", "Alt", "Meta"].includes(e.key)) {
        const keyName = formatKeyName(e.key);
        newKeys.add(keyName);
      }

      setKeys(newKeys);

      // Build shortcut string
      const parts: string[] = [];
      
      // Add modifiers in order
      if (newKeys.has("Ctrl")) parts.push("Ctrl");
      if (newKeys.has("Shift")) parts.push("Shift");
      if (newKeys.has("Alt")) parts.push("Alt");
      
      // Add the main key
      for (const key of newKeys) {
        if (!["Ctrl", "Shift", "Alt"].includes(key)) {
          parts.push(key);
          break; // Only one main key
        }
      }

      const shortcut = parts.length > 0 ? parts.join("+") : "";
      setPendingHotkey(shortcut);
    };

    const handleKeyUp = () => {
      // Clear keys on key up
      setKeys(new Set());
    };

    window.addEventListener("keydown", handleKeyDown);
    window.addEventListener("keyup", handleKeyUp);

    return () => {
      window.removeEventListener("keydown", handleKeyDown);
      window.removeEventListener("keyup", handleKeyUp);
    };
  }, [mode, keys, lastKey, lastKeyTime]);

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

  const handleEdit = useCallback(async () => {
    // Pause hotkeys để tránh trigger khi đang edit
    try {
      await invoke("pause_win32_hotkeys");
      console.log("🛑 Paused Win32 hotkeys for editing");
    } catch (error) {
      console.error("Failed to pause hotkeys:", error);
    }
    
    setMode("edit");
    setKeys(new Set());
    setPendingHotkey("");
    setLastKey("");
    setLastKeyTime(0);
  }, []);

  const handleSave = useCallback(async () => {
    if (!pendingHotkey) {
      return;
    }

    onChange(pendingHotkey);
    setMode("display");
    
    // Resume hotkeys sau khi save
    try {
      await invoke("resume_win32_hotkeys");
      console.log("▶️  Resumed Win32 hotkeys");
    } catch (error) {
      console.error("Failed to resume hotkeys:", error);
    }
  }, [pendingHotkey, onChange]);

  const handleCancel = useCallback(async () => {
    setMode("display");
    setKeys(new Set());
    setPendingHotkey("");
    setLastKey("");
    setLastKeyTime(0);
    
    // Resume hotkeys sau khi cancel
    try {
      await invoke("resume_win32_hotkeys");
      console.log("▶️  Resumed Win32 hotkeys");
    } catch (error) {
      console.error("Failed to resume hotkeys:", error);
    }
  }, []);

  // Format display value
  const displayValue = value || placeholder;

  if (mode === "edit") {
    return (
      <div className="flex items-center justify-between gap-4">
        {label && (
          <label className="text-xs font-medium min-w-fit">{label}</label>
        )}
        <div className="flex gap-2 w-[200px]">
          <div className={cn(
            "flex-1 rounded-md border px-2 py-0 text-xs h-[24px] flex items-center",
            "bg-muted/50 font-mono",
            "border-input"
          )}>
            {pendingHotkey ? (
              <span className="font-semibold">{pendingHotkey}</span>
            ) : (
              <span className="text-muted-foreground">{placeholder}</span>
            )}
          </div>
          <Button
            size="sm"
            variant="outline"
            onClick={handleSave}
            disabled={!pendingHotkey}
            className="h-[24px] w-[24px] p-0 rounded-full"
          >
            <Check className="h-3 w-3" />
          </Button>
          <Button
            size="sm"
            variant="outline"
            onClick={handleCancel}
            className="h-[24px] w-[24px] p-0 rounded-full"
          >
            <X className="h-3 w-3" />
          </Button>
        </div>
      </div>
    );
  }

  return (
    <div className="flex items-center justify-between gap-4">
      {label && (
        <label className="text-xs font-medium min-w-fit">{label}</label>
      )}
      <div className="flex gap-2 w-[200px]">
        <div className="flex-1 rounded-md border border-input bg-background px-2 py-0 text-xs font-mono h-[24px] flex items-center">
          {displayValue}
        </div>
        <Button
          size="sm"
          variant="outline"
          onClick={handleEdit}
          className="h-[24px] w-[24px] p-0 rounded-full"
        >
          <Edit2 className="h-3 w-3" />
        </Button>
      </div>
    </div>
  );
});
