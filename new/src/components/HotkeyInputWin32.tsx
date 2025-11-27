import { Check, Edit2, X, Info } from "lucide-react";
import React, { useCallback, useEffect, useState } from "react";
import { Button } from "./ui/button";
import { cn } from "@/lib/utils";
import { Badge } from "./ui/badge";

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

  const handleEdit = useCallback(() => {
    setMode("edit");
    setKeys(new Set());
    setPendingHotkey("");
    setLastKey("");
    setLastKeyTime(0);
  }, []);

  const handleSave = useCallback(() => {
    if (!pendingHotkey) {
      return;
    }

    onChange(pendingHotkey);
    setMode("display");
  }, [pendingHotkey, onChange]);

  const handleCancel = useCallback(() => {
    setMode("display");
    setKeys(new Set());
    setPendingHotkey("");
    setLastKey("");
    setLastKeyTime(0);
  }, []);

  // Format display value
  const displayValue = value || placeholder;

  if (mode === "edit") {
    return (
      <div className="space-y-2">
        {label && <label className="text-sm font-medium">{label}</label>}
        <div className="flex gap-2">
          <div className={cn(
            "flex-1 rounded-md border px-3 py-2 text-sm",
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
          >
            <Check className="h-4 w-4" />
          </Button>
          <Button
            size="sm"
            variant="outline"
            onClick={handleCancel}
          >
            <X className="h-4 w-4" />
          </Button>
        </div>
        <div className="flex items-start gap-2 text-xs text-muted-foreground">
          <Info className="h-3 w-3 mt-0.5 flex-shrink-0" />
          <div className="space-y-1">
            <p>Press Escape to cancel</p>
            <p>Supports: Single keys (F5, Space), Combinations (Ctrl+T), Double-press (press same key twice)</p>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-2">
      {label && (
        <div className="flex items-center gap-2">
          <label className="text-sm font-medium">{label}</label>
          <Badge variant="secondary" className="text-xs">
            Win32
          </Badge>
        </div>
      )}
      <div className="flex gap-2">
        <div className="flex-1 rounded-md border border-input bg-background px-3 py-2 text-sm font-mono">
          {displayValue}
        </div>
        <Button
          size="sm"
          variant="outline"
          onClick={handleEdit}
        >
          <Edit2 className="h-4 w-4" />
        </Button>
      </div>
    </div>
  );
});
