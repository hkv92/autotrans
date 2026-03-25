import { useVoiceToText } from "@/hooks/useVoiceToText";
import { useSettings } from "@/contexts/SettingsContext";
import type { RecordingState } from "@/types/voice";

/**
 * VoiceOverlay - Floating indicator khi dang ghi am
 * Chi hien thi khi voice session active (connecting/recording/processing)
 * Error chi log ra console/file, khong hien thi cho user
 * 
 * Nut "Dung":
 * - Toggle mode (push_to_talk=false): Hien thi nut, user can biet phim tat de dung
 * - Push-to-talk mode (push_to_talk=true): An nut, user chi can nha phim la dung
 */
export function VoiceOverlay() {
  const { settings } = useSettings();
  const {
    recordingState,
    transcript,
    translatedText,
    isActive,
    stopRecording,
  } = useVoiceToText();

  // Chi hien thi khi dang active (connecting/recording/processing)
  if (!isActive) return null;

  // Check push-to-talk mode
  const isPushToTalk = settings?.voice?.push_to_talk ?? false;

  return (
    <div className="fixed bottom-4 left-1/2 -translate-x-1/2 z-[9999] pointer-events-auto">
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
              onClick={stopRecording}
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

  // idle hoac error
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

