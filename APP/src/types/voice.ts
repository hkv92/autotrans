// Types matching Rust VoiceEvent tagged enum serialization
// Backend: #[serde(rename_all = "snake_case")] cho RecordingState
// Backend: #[serde(tag = "type")] cho VoiceEvent

// RecordingState - externally tagged + rename_all = "snake_case"
// Simple variants → string, Error(String) → { error: "msg" }
export type RecordingState =
  | "idle"
  | "connecting"
  | "recording"
  | "processing"
  | { error: string };

// VoiceEvent - internally tagged with "type" field
export type VoiceEvent =
  | { type: "StateChanged"; state: RecordingState }
  | { type: "TranscriptUpdate"; original: string; translated: string | null; is_final: boolean }
  | { type: "Error"; message: string }
  | { type: "Finished"; final_text: string; was_translated: boolean };

// Thong tin mic device (matching Rust MicDevice - chi co name va is_default)
export interface MicDevice {
  name: string;
  is_default: boolean;
}

