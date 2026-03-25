import type { RecordingState, VoiceEvent } from "@/types/voice";
import type { Settings } from "@/types/settings";
import { useEffect, useState } from "react";
import { listen } from "@tauri-apps/api/event";
import { invoke } from "@tauri-apps/api/core";

/**
 * VoiceOverlayWindow - Overlay window noi tren man hinh
 * QUAN TRONG: Window rieng biet, KHONG share React context voi main window
 * Phai listen Tauri events truc tiep, KHONG dung useVoiceToText hook
 * Error chi log ra console/file, khong hien thi cho user
 * 
 * Nut "Dung":
 * - Toggle mode (push_to_talk=false): Hien thi nut, user can biet phim tat de dung
 * - Push-to-talk mode (push_to_talk=true): An nut, user chi can nha phim la dung
 */
export function VoiceOverlayWindow() {
  const [recordingState, setRecordingState] = useState<RecordingState>("idle");
  const [transcript, setTranscript] = useState("");
  const [translatedText, setTranslatedText] = useState("");
  const [isPushToTalk, setIsPushToTalk] = useState(false);

  // Load settings de biet push_to_talk mode
  useEffect(() => {
    const loadSettings = async () => {
      try {
        const settings = await invoke<Settings>("get_settings");
        setIsPushToTalk(settings.voice?.push_to_talk ?? false);
        console.log("🎤 [Overlay] Settings loaded, push_to_talk:", settings.voice?.push_to_talk);
      } catch (err) {
        console.error("🎤 [Overlay] Failed to load settings:", err);
      }
    };
    
    // Load ban dau
    loadSettings();
    
    // Listen settings-changed event de update khi user thay doi trong settings window
    const unlistenPromise = listen<Settings>("settings-changed", (event) => {
      const newSettings = event.payload;
      const newIsPushToTalk = newSettings.voice?.push_to_talk ?? false;
      console.log("🎤 [Overlay] Settings changed, push_to_talk:", newIsPushToTalk);
      setIsPushToTalk(newIsPushToTalk);
    });
    
    return () => {
      unlistenPromise.then((unlisten) => unlisten());
    };
  }, []);

  // Listen voice events truc tiep tu Tauri
  useEffect(() => {
    console.log("🎤 [Overlay] Setting up event listener");

    const unlistenPromise = listen<VoiceEvent>("voice-event", (event) => {
      console.log("🎤 [Overlay] Event received:", event.payload);

      const payload = event.payload;

      if (payload.type === "StateChanged") {
        setRecordingState(payload.state);
        console.log("🎤 [Overlay] State changed to:", payload.state);
      } else if (payload.type === "TranscriptUpdate") {
        setTranscript(payload.original);
        setTranslatedText(payload.translated || "");
        console.log("🎤 [Overlay] Transcript updated:", payload.original);
      } else if (payload.type === "Error") {
        // Chi log error, khong hien thi UI
        console.error("🎤 [Overlay] Error:", payload.message);
      } else if (payload.type === "Finished") {
        // Reset sau khi hoan thanh
        setTimeout(() => {
          setTranscript("");
          setTranslatedText("");
        }, 2000);
      }
    });

    return () => {
      unlistenPromise.then((unlisten) => unlisten());
    };
  }, []);

  // Tinh isActive tu recordingState
  const isActive = recordingState === "connecting" || recordingState === "recording" || recordingState === "processing";

  // Stop recording handler - goi Tauri command truc tiep
  const handleStopRecording = async () => {
    try {
      await invoke("stop_voice_recording");
    } catch (err) {
      console.error("🎤 [Overlay] Failed to stop recording:", err);
    }
  };

  // Chi hien thi khi active
  if (!isActive) {
    return null;
  }

  return (
    <div className="bg-zinc-900/95 border border-zinc-700 rounded-xl shadow-2xl px-4 py-3 min-w-[320px] max-w-[500px] backdrop-blur-sm">
      {/* Header: trang thai + nut dung (chi hien thi trong toggle mode) */}
      <div className="flex items-center justify-between gap-3 mb-1">
        <div className="flex items-center gap-2">
          <StatusIndicator state={recordingState} />
          <span className="text-xs text-zinc-400">
            {getStateLabel(recordingState)}
          </span>
        </div>

        {/* Chi hien thi nut Dung trong toggle mode */}
        {!isPushToTalk && (
          <button
            onClick={handleStopRecording}
            className="text-xs text-red-400 hover:text-red-300 px-2 py-0.5 rounded border border-red-800 hover:border-red-600 transition-colors"
          >
            Dừng (Ctrl+Space)
          </button>
        )}
      </div>

      {/* Transcript */}
      {transcript && (
        <div className="mt-1">
          <p className="text-sm text-zinc-200 leading-relaxed break-words">
            {transcript}
          </p>
          {translatedText && (
            <p className="text-xs text-blue-400 mt-1 leading-relaxed break-words">
              {translatedText}
            </p>
          )}
        </div>
      )}
    </div>
  );
}

/** Dot indicator voi animation theo trang thai */
function StatusIndicator({ state }: { state: RecordingState }) {
  if (state === "connecting") {
    return (
      <span className="relative flex h-2.5 w-2.5">
        <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-yellow-400 opacity-75" />
        <span className="relative inline-flex rounded-full h-2.5 w-2.5 bg-yellow-500" />
      </span>
    );
  }

  if (state === "recording") {
    return (
      <span className="relative flex h-2.5 w-2.5">
        <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-red-400 opacity-75" />
        <span className="relative inline-flex rounded-full h-2.5 w-2.5 bg-red-500" />
      </span>
    );
  }

  if (state === "processing") {
    return (
      <span className="relative flex h-2.5 w-2.5">
        <span className="animate-pulse absolute inline-flex h-full w-full rounded-full bg-blue-400 opacity-75" />
        <span className="relative inline-flex rounded-full h-2.5 w-2.5 bg-blue-500" />
      </span>
    );
  }

  // idle
  return <span className="inline-flex rounded-full h-2.5 w-2.5 bg-zinc-600" />;
}

/** Label hien thi theo trang thai */
function getStateLabel(state: RecordingState): string {
  if (state === "connecting") return "Đang kết nối...";
  if (state === "recording") return "Đang ghi âm";
  if (state === "processing") return "Đang xử lý...";
  if (state === "idle") return "Sẵn sàng";
  // Error state: khong hien thi, chi log
  return "";
}

