import { Check, Edit2, X } from "lucide-react";
import React, { useCallback, useEffect, useState } from "react";
import { Button } from "./ui/button";
import { cn } from "@/lib/utils";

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
  const [mode, setMode] = useState<"display" | "edit">("display");
  const [keys, setKeys] = useState<Set<string>>(new Set());
  const [pendingHotkey, setPendingHotkey] = useState("");
  const [error, setError] = useState<string>("");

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
      if (e.ctrlKey || e.metaKey) newKeys.add("CommandOrControl");
      if (e.shiftKey) newKeys.add("Shift");
      if (e.altKey) newKeys.add("Alt");

      // Add the actual key
      if (!["Control", "Shift", "Alt", "Meta"].includes(e.key)) {
        const key = e.key.toUpperCase();
        
        // Only allow letters A-Z
        if (key.length === 1 && /[A-Z]/.test(key)) {
          newKeys.add(key);
        }
      }

      setKeys(newKeys);

      // Build shortcut string
      const parts: string[] = [];
      if (newKeys.has("CommandOrControl")) parts.push("CommandOrControl");
      if (newKeys.has("Shift")) parts.push("Shift");
      if (newKeys.has("Alt")) parts.push("Alt");
      
      // Add the letter key
      for (const key of newKeys) {
        if (!["CommandOrControl", "Shift", "Alt"].includes(key)) {
          parts.push(key);
        }
      }

      const shortcut = parts.join("+");
      setPendingHotkey(shortcut);
      
      // Validate
      if (parts.length < 2) {
        setError("Must include at least one modifier key");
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

  const handleEdit = useCallback(() => {
    setMode("edit");
    setKeys(new Set());
    setPendingHotkey("");
    setError("");
  }, []);

  const handleSave = useCallback(() => {
    if (error || !pendingHotkey) {
      return;
    }

    onChange(pendingHotkey);
    setMode("display");
  }, [error, pendingHotkey, onChange]);

  const handleCancel = useCallback(() => {
    setMode("display");
    setKeys(new Set());
    setPendingHotkey("");
    setError("");
  }, []);

  // Format display value
  const displayValue = value || placeholder;
  const formattedValue = displayValue
    .replace(/CommandOrControl/g, "Ctrl")
    .replace(/\+/g, " + ");

  if (mode === "edit") {
    return (
      <div className="space-y-2">
        {label && <label className="text-sm font-medium">{label}</label>}
        <div className="flex gap-2">
          <div className={cn(
            "flex-1 rounded-md border px-3 py-2 text-sm",
            "bg-muted/50 font-mono",
            error ? "border-destructive" : "border-input"
          )}>
            {pendingHotkey ? (
              pendingHotkey.replace(/CommandOrControl/g, "Ctrl").replace(/\+/g, " + ")
            ) : (
              <span className="text-muted-foreground">{placeholder}</span>
            )}
          </div>
          <Button
            size="sm"
            variant="outline"
            onClick={handleSave}
            disabled={!!error || !pendingHotkey}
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
        {error && (
          <p className="text-xs text-destructive">{error}</p>
        )}
        <p className="text-xs text-muted-foreground">
          Press Escape to cancel. Must include at least one modifier key (Ctrl, Shift, Alt).
        </p>
      </div>
    );
  }

  return (
    <div className="space-y-2">
      {label && <label className="text-sm font-medium">{label}</label>}
      <div className="flex gap-2">
        <div className="flex-1 rounded-md border border-input bg-background px-3 py-2 text-sm font-mono">
          {formattedValue}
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
