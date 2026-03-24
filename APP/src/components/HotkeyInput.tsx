import React, { useCallback, useEffect, useState, useRef } from "react";
import { cn } from "@/lib/utils";
import { useSettings } from "@/hooks/useSettings";
import type { ShortcutBinding } from "@/types/settings";

interface HotkeyInputProps {
  bindingId: string;
  label?: string;
  description?: string;
  disabled?: boolean;
}

export const HotkeyInput = React.memo(function HotkeyInput({
  bindingId,
  label,
  description,
  disabled = false,
}: HotkeyInputProps) {
  const { getBindings, changeBinding, resetBinding, suspendBinding, resumeBinding } = useSettings();
  const [binding, setBinding] = useState<ShortcutBinding | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isRecording, setIsRecording] = useState(false);
  const [keys, setKeys] = useState<Set<string>>(new Set());
  const [recordedKeys, setRecordedKeys] = useState<string[]>([]);
  const [originalValue, setOriginalValue] = useState("");
  const [isUpdating, setIsUpdating] = useState(false);
  const shortcutRef = useRef<HTMLDivElement | null>(null);

  // Load binding on mount
  useEffect(() => {
    const loadBinding = async () => {
      setIsLoading(true);
      const bindings = await getBindings();
      if (bindings[bindingId]) {
        setBinding(bindings[bindingId]);
      }
      setIsLoading(false);
    };
    loadBinding();
  }, [bindingId, getBindings]);

  // Keyboard event handlers
  useEffect(() => {
    if (!isRecording || !binding) return;

    let cleanup = false;

    const handleKeyDown = (e: KeyboardEvent) => {
      if (cleanup) return;
      if (e.repeat) return;

      e.preventDefault();
      e.stopPropagation();

      // Handle Escape to cancel
      if (e.key === "Escape") {
        handleCancel();
        return;
      }

      const newKeys = new Set(keys);
      const newRecordedKeys = [...recordedKeys];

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
        let keyName = "";

        // Space key
        if (e.key === " ") {
          keyName = "Space";
        }
        // Letters A-Z
        else if (e.key.length === 1 && /[A-Za-z]/.test(e.key)) {
          keyName = e.key.toUpperCase();
        }
        // Function keys
        else if (/^F\d+$/.test(e.key)) {
          keyName = e.key;
        }
        // Other special keys
        else {
          keyName = e.key;
        }

        if (keyName) {
          newKeys.add(keyName);
          if (!newRecordedKeys.includes(keyName)) newRecordedKeys.push(keyName);
        }
      }

      setKeys(newKeys);
      setRecordedKeys(newRecordedKeys);
    };

    const handleKeyUp = async (e: KeyboardEvent) => {
      if (cleanup) return;
      e.preventDefault();
      e.stopPropagation();

      const keyName = e.key === " " ? "Space" :
                      e.key.length === 1 && /[A-Za-z]/.test(e.key) ? e.key.toUpperCase() :
                      ["Control", "Meta"].includes(e.key) ? "Ctrl" :
                      e.key;

      // Remove from currently pressed keys
      const updatedKeys = new Set(keys);
      updatedKeys.delete(keyName);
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

        // Save the new shortcut via backend
        setIsUpdating(true);
        const response = await changeBinding(bindingId, newShortcut);
        
        if (response.success && response.binding) {
          setBinding(response.binding);
          console.log(`✅ Binding '${bindingId}' changed to '${newShortcut}'`);
        } else {
          console.error("Failed to change binding:", response.error);
          // Restore original on error
          if (originalValue) {
            await changeBinding(bindingId, originalValue);
          }
        }
        
        setIsUpdating(false);
        setIsRecording(false);
        setKeys(new Set());
        setRecordedKeys([]);
        setOriginalValue("");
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
  }, [isRecording, keys, recordedKeys, bindingId, changeBinding, originalValue, binding]);

  const startRecording = useCallback(async () => {
    if (isRecording || disabled) return;

    // Suspend binding to avoid triggering while editing
    await suspendBinding(bindingId);

    setOriginalValue(binding?.current_binding || "");
    setIsRecording(true);
    setKeys(new Set());
    setRecordedKeys([]);
  }, [isRecording, disabled, bindingId, binding?.current_binding, suspendBinding]);

  const handleCancel = useCallback(async () => {
    setIsRecording(false);
    setKeys(new Set());
    setRecordedKeys([]);

    // Resume binding
    await resumeBinding(bindingId);
    
    // Restore original value if changed
    if (originalValue && binding?.current_binding !== originalValue) {
      await changeBinding(bindingId, originalValue);
      const bindings = await getBindings();
      if (bindings[bindingId]) {
        setBinding(bindings[bindingId]);
      }
    }
    
    setOriginalValue("");
  }, [bindingId, originalValue, binding, changeBinding, getBindings, resumeBinding]);

  const handleReset = useCallback(async () => {
    setIsUpdating(true);
    const response = await resetBinding(bindingId);
    
    if (response.success && response.binding) {
      setBinding(response.binding);
      console.log(`🔄 Binding '${bindingId}' reset to default`);
    }
    
    setIsUpdating(false);
  }, [bindingId, resetBinding]);

  // Format current keys being recorded
  const formatCurrentKeys = (): string => {
    if (recordedKeys.length === 0) return "Nhấn phím...";
    return recordedKeys.join(" + ");
  };

  // Format display value
  const formatShortcut = (shortcut: string): string => {
    return shortcut.replace(/\+/g, " + ");
  };

  if (isLoading) {
    return (
      <div className="grid grid-cols-[1fr_120px] gap-x-2 items-center">
        {label && <label className="text-xs font-medium">{label}</label>}
        <div className="text-xs text-muted-foreground">Đang tải...</div>
      </div>
    );
  }

  if (!binding) {
    return (
      <div className="grid grid-cols-[1fr_120px] gap-x-2 items-center">
        {label && <label className="text-xs font-medium">{label}</label>}
        <div className="text-xs text-muted-foreground">Không tìm thấy</div>
      </div>
    );
  }

  const currentValue = binding.current_binding;

  return (
    <div className="flex items-center justify-between py-1.5 px-2 rounded hover:bg-muted/30">
      <div className="flex flex-col gap-0.5">
        {label && <label className="text-xs font-medium">{label}</label>}
        {description && <span className="text-[10px] text-muted-foreground">{description}</span>}
      </div>
      <div className="flex items-center gap-1">
        {isRecording ? (
          <div
            ref={shortcutRef}
            className={cn(
              "px-2 py-1 text-xs font-semibold rounded-md border min-w-[100px] text-center",
              "border-primary bg-primary/30"
            )}
          >
            {formatCurrentKeys()}
          </div>
        ) : (
          <div
            className={cn(
              "px-2 py-1 text-xs font-semibold rounded-md border min-w-[100px] text-center cursor-pointer transition-colors",
              "border-input bg-background hover:bg-primary/10 hover:border-primary",
              disabled && "opacity-50 cursor-not-allowed"
            )}
            onClick={startRecording}
          >
            {formatShortcut(currentValue)}
          </div>
        )}
        <button
          type="button"
          onClick={handleReset}
          disabled={isUpdating || disabled || currentValue === binding.default_binding}
          className={cn(
            "px-2 py-1 text-xs rounded-md border border-input hover:bg-primary/10 hover:border-primary transition-colors",
            "disabled:opacity-50 disabled:cursor-not-allowed"
          )}
          title="Khôi phục mặc định"
        >
          ↺
        </button>
      </div>
    </div>
  );
});
