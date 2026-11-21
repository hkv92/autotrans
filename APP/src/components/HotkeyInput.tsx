import React, { useCallback, useEffect, useRef, useState } from "react";
import { RotateCcw } from "lucide-react";
import { useSettings } from "@/hooks/useSettings";
import type { ShortcutBinding } from "@/types/settings";

interface HotkeyInputProps {
  bindingId: string;
}

const MODIFIER_CODES: Record<string, string> = {
  ControlLeft: "Ctrl",
  ControlRight: "Ctrl",
  ShiftLeft: "Shift",
  ShiftRight: "Shift",
  AltLeft: "Alt",
  AltRight: "Alt",
};
const MODIFIER_ORDER = ["Ctrl", "Shift", "Alt"];

/** Đổi `KeyboardEvent.code` thành tên phím mà Rust (global-hotkey) hiểu. */
function keyNameFromCode(code: string): string | null {
  if (code in MODIFIER_CODES || code.startsWith("Meta")) return null;
  if (/^Key[A-Z]$/.test(code)) return code.slice(3);
  if (/^Digit\d$/.test(code)) return code.slice(5);
  return code || null;
}

/** Ô bắt phím tắt: bấm vào, nhấn tổ hợp mới, nhả hết phím thì lưu. Esc hoặc bấm ra ngoài thì hủy. */
export const HotkeyInput = React.memo(function HotkeyInput({ bindingId }: HotkeyInputProps) {
  const { getBindings, changeBinding, resetBinding, suspendBinding, resumeBinding } = useSettings();
  const [binding, setBinding] = useState<ShortcutBinding | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isRecording, setIsRecording] = useState(false);
  const [preview, setPreview] = useState<string[]>([]);
  const [error, setError] = useState("");
  const [isUpdating, setIsUpdating] = useState(false);
  const boxRef = useRef<HTMLDivElement | null>(null);

  // Trạng thái bắt phím nằm trong ref để handler không bị đóng băng giá trị cũ
  const downRef = useRef<Set<string>>(new Set());
  const comboRef = useRef<string[]>([]);

  useEffect(() => {
    let alive = true;
    getBindings().then((all) => {
      if (!alive) return;
      setBinding(all[bindingId] ?? null);
      setIsLoading(false);
    });
    const onChanged = () => {
      getBindings().then((all) => alive && setBinding(all[bindingId] ?? null));
    };
    window.addEventListener("focus", onChanged);
    return () => {
      alive = false;
      window.removeEventListener("focus", onChanged);
    };
  }, [bindingId, getBindings]);

  const stopRecording = useCallback(async () => {
    setIsRecording(false);
    setPreview([]);
    downRef.current = new Set();
    comboRef.current = [];
    await resumeBinding();
  }, [resumeBinding]);

  const commit = useCallback(
    async (combo: string[]) => {
      const mods = MODIFIER_ORDER.filter((m) => combo.includes(m));
      const main = combo.filter((k) => !MODIFIER_ORDER.includes(k));
      if (main.length === 0) {
        setError("Cần thêm một phím thường (không chỉ Ctrl/Shift/Alt)");
        await stopRecording();
        return;
      }
      const shortcut = [...mods, ...main].join("+");

      setIsUpdating(true);
      const response = await changeBinding(bindingId, shortcut);
      if (response.success && response.binding) {
        setBinding(response.binding);
        setError("");
      } else {
        setError(response.error ?? "Không đổi được phím tắt");
      }
      setIsUpdating(false);
      await stopRecording();
    },
    [bindingId, changeBinding, stopRecording]
  );

  useEffect(() => {
    if (!isRecording) return;

    const onKeyDown = (e: KeyboardEvent) => {
      e.preventDefault();
      e.stopPropagation();
      if (e.repeat) return;
      if (e.code === "Escape") {
        void stopRecording();
        return;
      }
      downRef.current.add(e.code);
      const name = MODIFIER_CODES[e.code] ?? keyNameFromCode(e.code);
      if (name && !comboRef.current.includes(name)) {
        comboRef.current = [...comboRef.current, name];
        setPreview(comboRef.current);
      }
    };

    const onKeyUp = (e: KeyboardEvent) => {
      e.preventDefault();
      e.stopPropagation();
      downRef.current.delete(e.code);
      if (downRef.current.size === 0 && comboRef.current.length > 0) {
        void commit(comboRef.current);
      }
    };

    const onClickOutside = (e: MouseEvent) => {
      if (boxRef.current && !boxRef.current.contains(e.target as Node)) {
        void stopRecording();
      }
    };

    window.addEventListener("keydown", onKeyDown, true);
    window.addEventListener("keyup", onKeyUp, true);
    window.addEventListener("mousedown", onClickOutside);
    return () => {
      window.removeEventListener("keydown", onKeyDown, true);
      window.removeEventListener("keyup", onKeyUp, true);
      window.removeEventListener("mousedown", onClickOutside);
    };
  }, [isRecording, commit, stopRecording]);

  const startRecording = useCallback(async () => {
    if (isRecording || isUpdating) return;
    setError("");
    // Tạm ngắt mọi phím tắt để bấm thử tổ hợp không kích hoạt chức năng nào
    await suspendBinding();
    downRef.current = new Set();
    comboRef.current = [];
    setPreview([]);
    setIsRecording(true);
  }, [isRecording, isUpdating, suspendBinding]);

  const handleReset = useCallback(async () => {
    setIsUpdating(true);
    const response = await resetBinding(bindingId);
    if (response.success && response.binding) {
      setBinding(response.binding);
      setError("");
    } else {
      setError(response.error ?? "Không khôi phục được");
    }
    setIsUpdating(false);
  }, [bindingId, resetBinding]);

  if (isLoading) return <div className="neu-key opacity-50">...</div>;
  if (!binding) return <div className="neu-key is-error">Không tìm thấy</div>;

  const label = isRecording
    ? preview.length > 0
      ? preview.join(" + ")
      : "Nhấn phím..."
    : binding.currentBinding.replace(/\+/g, " + ");

  return (
    <div className="flex flex-col gap-0.5 w-full min-w-0">
      <div className="flex items-center gap-1.5">
        <div
          ref={boxRef}
          role="button"
          tabIndex={0}
          title={isRecording ? "Esc để hủy" : "Bấm để đổi phím tắt"}
          className={`neu-key ${isRecording ? "is-recording" : ""}`}
          onClick={startRecording}
          onKeyDown={(e) => {
            if (!isRecording && (e.key === "Enter" || e.key === " ")) {
              e.preventDefault();
              void startRecording();
            }
          }}
        >
          {label}
        </div>
        <button
          type="button"
          className="neu-icon"
          title="Khôi phục mặc định"
          onClick={handleReset}
          disabled={isUpdating || isRecording || binding.currentBinding === binding.defaultBinding}
        >
          <RotateCcw size={12} />
        </button>
      </div>
      {error && <div className="text-[11px] text-red-600 leading-tight">{error}</div>}
    </div>
  );
});
