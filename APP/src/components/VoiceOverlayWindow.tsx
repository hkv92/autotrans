import type { RecordingState, VoiceEvent } from "@/types/voice";
import type { Settings } from "@/types/settings";
import { useEffect, useState } from "react";
import { listen } from "@tauri-apps/api/event";
import { invoke } from "@tauri-apps/api/core";
import { Square } from "lucide-react";

const MAX_DISPLAY_CHARS = 120;

function trimText(text: string): string {
  const chars = Array.from(text);
  return chars.length > MAX_DISPLAY_CHARS ? "..." + chars.slice(-MAX_DISPLAY_CHARS).join("") : text;
}

/**
 * Overlay ghi âm nổi trên màn hình.
 * Cửa sổ riêng, không dùng chung React context với cửa sổ Cài đặt,
 * nên tự nghe sự kiện Tauri. Lỗi chỉ ghi log, không hiện cho người dùng.
 */
export function VoiceOverlayWindow() {
  const [recordingState, setRecordingState] = useState<RecordingState>("idle");
  const [transcript, setTranscript] = useState("");
  const [translatedText, setTranslatedText] = useState("");
  const [isPushToTalk, setIsPushToTalk] = useState(false);
  const [stopHint, setStopHint] = useState("");

  // Đọc chế độ nhấn giữ và phím ghi âm, cập nhật khi cài đặt đổi
  useEffect(() => {
    const apply = (s: Settings) => {
      setIsPushToTalk(s.voice?.push_to_talk ?? false);
      setStopHint(s.bindings?.transcribe?.currentBinding ?? "");
    };
    invoke<Settings>("get_settings").then(apply).catch((err) => console.error("[Overlay] get_settings:", err));
    const unlisten = listen<Settings>("settings-changed", (e) => apply(e.payload));
    return () => {
      unlisten.then((fn) => fn());
    };
  }, []);

  useEffect(() => {
    const unlisten = listen<VoiceEvent>("voice-event", (event) => {
      const payload = event.payload;
      if (payload.type === "StateChanged") {
        setRecordingState(payload.state);
      } else if (payload.type === "TranscriptUpdate") {
        setTranscript(trimText(payload.original));
        setTranslatedText(payload.translated ? trimText(payload.translated) : "");
      } else if (payload.type === "Error") {
        console.error("[Overlay] Error:", payload.message);
      } else if (payload.type === "Finished") {
        setTimeout(() => {
          setTranscript("");
          setTranslatedText("");
        }, 2000);
      }
    });
    return () => {
      unlisten.then((fn) => fn());
    };
  }, []);

  const isActive =
    recordingState === "connecting" || recordingState === "recording" || recordingState === "processing";
  if (!isActive) return null;

  const handleStop = async () => {
    try {
      await invoke("stop_voice_recording");
    } catch (err) {
      console.error("[Overlay] Failed to stop recording:", err);
    }
  };

  return (
    <div className="neu-pop m-1 px-4 py-3">
      <div className="flex items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <span className={`neu-dot ${dotClass(recordingState)}`} />
          <span className="text-[12px] font-bold text-gray-600">{stateLabel(recordingState)}</span>
        </div>

        {!isPushToTalk && (
          <button className="nb-btn is-danger text-[12px]" onClick={handleStop}>
            <Square size={11} fill="currentColor" />
            Dừng{stopHint ? ` (${stopHint})` : ""}
          </button>
        )}
      </div>

      {transcript && (
        <div className="neu-in mt-2 px-3 py-2">
          <p className="text-[13px] leading-relaxed break-words">{transcript}</p>
          {translatedText && (
            <p className="mt-1 text-[13px] leading-relaxed break-words text-blue-700">{translatedText}</p>
          )}
        </div>
      )}
    </div>
  );
}

function dotClass(state: RecordingState): string {
  if (state === "connecting") return "is-connecting";
  if (state === "recording") return "is-rec";
  if (state === "processing") return "is-processing";
  return "";
}

function stateLabel(state: RecordingState): string {
  if (state === "connecting") return "Đang kết nối...";
  if (state === "recording") return "Đang ghi âm";
  if (state === "processing") return "Đang xử lý...";
  return "Sẵn sàng";
}
