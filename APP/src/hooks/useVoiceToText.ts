import { useState, useCallback, useRef, useEffect } from "react";
import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";
import type { VoiceEvent, RecordingState } from "@/types/voice";

/**
 * useVoiceToText - Hook quan ly toan bo voice-to-text
 * - Listen "voice-event" tu backend
 * - Quan ly state: recordingState, transcript, error
 * - Expose start/stop/toggle recording
 */
export function useVoiceToText() {
  const [recordingState, setRecordingState] = useState<RecordingState>("idle");
  const [transcript, setTranscript] = useState("");
  const [translatedText, setTranslatedText] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Ref de toggle check (avoid stale closure)
  const recordingStateRef = useRef<RecordingState>("idle");
  recordingStateRef.current = recordingState;

  // Listen for voice events from backend
  useEffect(() => {
    const unlistenPromise = listen<VoiceEvent>("voice-event", (event) => {
      const payload = event.payload;
      console.log("🎤 [Voice] Event:", payload);

      switch (payload.type) {
        case "StateChanged":
          setRecordingState(payload.state);
          // Clear error + transcript when starting new session (connecting)
          if (payload.state === "connecting") {
            setError(null);
            setTranscript("");
            setTranslatedText(null);
          }
          break;

        case "TranscriptUpdate":
          setTranscript(payload.original);
          setTranslatedText(payload.translated);
          break;

        case "Error":
          setError(payload.message);
          console.error("🎤 [Voice] Error:", payload.message);
          break;

        case "Finished":
          console.log("🎤 [Voice] Finished:", payload.final_text);
          setRecordingState("idle");
          break;
      }
    });

    return () => {
      unlistenPromise.then((unlisten) => unlisten());
    };
  }, []);

  // Start recording
  const startRecording = useCallback(async () => {
    try {
      setError(null);
      setTranscript("");
      setTranslatedText(null);
      console.log("🎤 [Voice] Starting recording...");
      await invoke("start_voice_recording");
    } catch (err) {
      const msg = String(err);
      setError(msg);
      setRecordingState("idle");
      console.error("🎤 [Voice] Failed to start:", msg);
    }
  }, []);

  // Stop recording
  const stopRecording = useCallback(async () => {
    try {
      console.log("🎤 [Voice] Stopping recording...");
      await invoke("stop_voice_recording");
    } catch (err) {
      const msg = String(err);
      setError(msg);
      console.error("🎤 [Voice] Failed to stop:", msg);
    }
  }, []);

  // Toggle: F6 lan 1 = start, F6 lan 2 = stop
  // Su dung backend command toggle_voice_recording (tu dong xu ly state)
  const toggleRecording = useCallback(async () => {
    try {
      console.log("🎤 [Voice] Toggling recording...");
      const result = await invoke<string>("toggle_voice_recording");
      console.log("🎤 [Voice] Toggle result:", result);
    } catch (err) {
      const msg = String(err);
      setError(msg);
      console.error("🎤 [Voice] Failed to toggle:", msg);
    }
  }, []);

  // Helper: check xem dang recording hay khong
  const isActive = recordingState === "connecting" 
    || recordingState === "recording" 
    || recordingState === "processing";

  return {
    recordingState,
    transcript,
    translatedText,
    error,
    isActive,
    startRecording,
    stopRecording,
    toggleRecording,
  };
}

