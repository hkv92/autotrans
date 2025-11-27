import { Check, Edit2, X } from "lucide-react";
import React, { useCallback, useEffect, useState } from "react";
import { Button } from "./ui/button";
import { cn } from "@/lib/utils";
import { useHotkey } from "@/hooks/useHotkey";

interface HotkeyInputProps {
  value: string;
  onChange: (value: string) => void;
  placeholder?: string;
  label?: string;
}

export const HotkeyInput = React.memo(function HotkeyInput({ 
  value, 
  onChange, 
  placeholder = "Press keys...",
  label
}: HotkeyInputProps) {
  const { unregisterHotkey, registerHotkey } = useHotkey();
  const [mode, setMode] = useState<"display" | "edit">("display");
  const [keys, setKeys] = useState<Set<string>>(new Set());
  const [pendingHotkey, setPendingHotkey] = useState("");
  const [error, setError] = useState<string>("");
  const [hotkeyName, setHotkeyName] = useState<string>(""); // Track hotkey name để unregister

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

      // Add modifier keys
      if (e.ctrlKey || e.metaKey) newKeys.add("Ctrl");
      if (e.shiftKey) newKeys.add("Shift");
      if (e.altKey) newKeys.add("Alt");

      // Add the actual key
      if (!["Control", "Shift", "Alt", "Meta"].includes(e.key)) {
        const key = e.key.toUpperCase();
        
        // Function keys (F1-F12)
        if (/^F([1-9]|1[0-2])$/.test(e.key)) {
          newKeys.add(e.key);
        }
        // Special keys
        else if ([" ", "Space", "Enter", "Tab", "Delete", "Backspace"].includes(e.key)) {
          const keyName = e.key === " " ? "Space" : e.key;
          newKeys.add(keyName);
        }
        // Letters A-Z
        else if (key.length === 1 && /[A-Z]/.test(key)) {
          newKeys.add(key);
        }
      }

      setKeys(newKeys);

      // Build shortcut string
      const parts: string[] = [];
      if (newKeys.has("Ctrl")) parts.push("Ctrl");
      if (newKeys.has("Shift")) parts.push("Shift");
      if (newKeys.has("Alt")) parts.push("Alt");
      
      // Add the letter key
      for (const key of newKeys) {
        if (!["Ctrl", "Shift", "Alt"].includes(key)) {
          parts.push(key);
        }
      }

      const shortcut = parts.join("+");
      setPendingHotkey(shortcut);
      
      // Validate - Allow single keys if they're function keys or special keys
      const isFunctionKey = /^F([1-9]|1[0-2])$/.test(shortcut);
      const isSpecialKey = ["Space", "Enter", "Tab", "Delete", "Backspace"].includes(shortcut);
      
      if (parts.length < 2 && !isFunctionKey && !isSpecialKey) {
        setError("Letters need modifier keys (or use F1-F12, Space, etc.)");
      } else {
        setError("");
      }
    };

    const handleKeyUp = () => {
      // Clear keys on key up to prepare for next combo
      setKeys(new Set());
    };

    window.addEventListener("keydown", handleKeyDown);
    window.addEventListener("keyup", handleKeyUp);

    return () => {
      window.removeEventListener("keydown", handleKeyDown);
      window.removeEventListener("keyup", handleKeyUp);
    };
  }, [mode, keys]);

  const handleEdit = useCallback(async () => {
    // Unregister hotkey tạm thời để tránh trigger khi đang edit
    if (value && label) {
      try {
        await unregisterHotkey();
        setHotkeyName(label);
        console.log(`🛑 Unregistered '${label}' for editing`);
      } catch (error) {
        console.error("Failed to unregister hotkey:", error);
      }
    }
    
    setMode("edit");
    setKeys(new Set());
    setPendingHotkey("");
    setError("");
  }, [value, label, unregisterHotkey]);

  const handleSave = useCallback(async () => {
    if (error || !pendingHotkey) {
      return;
    }

    onChange(pendingHotkey);
    setMode("display");
    
    // Re-register hotkey với shortcut mới (sẽ được handle bởi parent component)
    // Parent sẽ call registerHotkey, không cần làm gì ở đây
  }, [error, pendingHotkey, onChange]);

  const handleCancel = useCallback(async () => {
    setMode("display");
    setKeys(new Set());
    setPendingHotkey("");
    setError("");
    
    // Re-register hotkey cũ nếu có
    if (hotkeyName && value) {
      try {
        await registerHotkey(value);
        console.log(`▶️  Re-registered '${hotkeyName}' = '${value}'`);
      } catch (error) {
        console.error("Failed to re-register hotkey:", error);
      }
    }
  }, [hotkeyName, value, registerHotkey]);

  // Format display value
  const displayValue = value || placeholder;
  const formattedValue = displayValue.replace(/\+/g, " + ");

  if (mode === "edit") {
    return (
      <div className="flex items-center justify-between gap-4">
        {label && <label className="text-xs font-medium min-w-fit">{label}</label>}
        <div className="flex flex-col gap-1 w-[200px]">
          <div className="flex gap-2">
            <div className={cn(
              "flex-1 rounded-md border px-2 py-0 text-xs h-[24px] flex items-center",
              "bg-muted/50 font-mono",
              error ? "border-destructive" : "border-input"
            )}>
              {pendingHotkey ? (
                pendingHotkey.replace(/\+/g, " + ")
              ) : (
                <span className="text-muted-foreground">{placeholder}</span>
              )}
            </div>
            <Button
              size="sm"
              variant="outline"
              onClick={handleSave}
              disabled={!!error || !pendingHotkey}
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
          {error && (
            <p className="text-xs text-destructive">{error}</p>
          )}
        </div>
      </div>
    );
  }

  return (
    <div className="flex items-center justify-between gap-4">
      {label && <label className="text-xs font-medium min-w-fit">{label}</label>}
      <div className="flex gap-2 w-[200px]">
        <div className="flex-1 rounded-md border border-input bg-background px-2 py-0 text-xs font-mono h-[24px] flex items-center">
          {formattedValue}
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
