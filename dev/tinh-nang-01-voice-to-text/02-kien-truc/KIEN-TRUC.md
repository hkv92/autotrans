# Kiến trúc Voice-to-Text cho AutoTrans

## Tổng quan

Tích hợp Voice-to-Text vào AutoTrans app với kiến trúc modular:
- Backend: Rust modules trong `src-tauri/src/services/voice_to_text/`
- Frontend: React components + Tauri events
- State: Mở rộng Settings struct + VoiceRecordingState

## 1. Backend Modules

### Cấu trúc thư mục

```
src-tauri/src/
├── services/
│   ├── voice_to_text/           # NEW MODULE
│   │   ├── mod.rs               # Re-exports
│   │   ├── config.rs            # VoiceConfig struct
│   │   ├── audio.rs             # Mic capture + resampling
│   │   ├── soniox.rs            # WebSocket client
│   │   ├── pipeline.rs          # Orchestration
│   │   └── types.rs             # Shared types
│   ├── mod.rs                   # Thêm: pub mod voice_to_text;
│   └── ...existing files
├── commands/
│   ├── voice_to_text.rs         # Tauri commands
│   └── mod.rs                   # Thêm: pub mod voice_to_text;
└── lib.rs                       # Thêm: manage VoicePipeline + commands
```

### 1.1 config.rs — VoiceConfig struct

```rust
use serde::{Deserialize, Serialize};

#[derive(Debug, Clone, Serialize, Deserialize, PartialEq)]
pub enum TranslationMode {
    OneWay,  // Source → Target only
    TwoWay,  // Source ↔ Target bidirectional
}

#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct VoiceConfig {
    // API
    pub soniox_api_key: String,
    
    // Audio
    pub selected_mic: Option<String>,  // None = default device
    
    // Hotkey
    pub hotkey: String,  // e.g., "F6" - press-and-hold
    
    // Language
    pub language: String,  // Primary language: "vi", "en"
    
    // Translation
    pub translation_enabled: bool,
    pub translation_mode: TranslationMode,
    pub target_language: String,  // "en", "vi", etc.
}

impl Default for VoiceConfig {
    fn default() -> Self {
        Self {
            soniox_api_key: String::new(),
            selected_mic: None,
            hotkey: "F6".to_string(),
            language: "vi".to_string(),
            translation_enabled: true,
            translation_mode: TranslationMode::OneWay,
            target_language: "en".to_string(),
        }
    }
}
```

### 1.2 types.rs — Shared types

```rust
use serde::{Deserialize, Serialize};

/// Trang thai ghi am hien tai
#[derive(Debug, Clone, Serialize)]
pub enum RecordingState {
    Idle,
    Connecting,     // Dang ket noi Soniox
    Recording,      // Dang ghi + stream
    Processing,     // Dang doi ket qua cuoi
    Error(String),
}

/// Event gui toi frontend qua Tauri emit
#[derive(Debug, Clone, Serialize)]
#[serde(tag = "type")]
pub enum VoiceEvent {
    StateChanged { state: RecordingState },
    TranscriptUpdate { 
        original: String, 
        translated: Option<String>,
        is_final: bool,
    },
    Error { message: String },
    Finished { 
        final_text: String, 
        was_translated: bool,
    },
}

/// Internal: Audio chunk tu mic thread
pub enum AudioChunk {
    Samples(Vec<f32>),
    EndOfStream,
}

/// Internal: Soniox response
#[derive(Deserialize)]
pub struct SonioxResponse {
    #[serde(default)]
    pub tokens: Vec<SonioxToken>,
    #[serde(default)]
    pub finished: bool,
    #[serde(default)]
    pub error_code: Option<u32>,
    #[serde(default)]
    pub error_message: Option<String>,
}

#[derive(Deserialize)]
pub struct SonioxToken {
    pub text: String,
    #[serde(default)]
    pub is_final: bool,
    #[serde(default)]
    pub translation_status: Option<String>,
}
```

### 1.3 audio.rs — Mic capture + resampling

```rust
// Port tu buoc-03: build_stream, FrameResampler, f32_to_pcm_s16le
// Them: list_devices() -> Vec<MicDevice>

pub struct MicDevice {
    pub name: String,
    pub is_default: bool,
}

pub fn list_devices() -> Vec<MicDevice> { ... }
pub fn get_device(name: Option<&str>) -> Result<cpal::Device, String> { ... }
pub fn get_preferred_config(device: &cpal::Device) -> Result<cpal::SupportedStreamConfig, String> { ... }
pub fn build_stream_dispatch(...) -> Result<cpal::Stream, String> { ... }
pub fn f32_to_pcm_s16le(samples: &[f32]) -> Vec<u8> { ... }

pub struct FrameResampler { ... }
impl FrameResampler { pub fn new(), push(), finish() }
```

### 1.4 soniox.rs — WebSocket client

```rust
// Port tu buoc-03: connect, send config, receive tokens
// Them: Error handling, reconnect logic

pub const SONIOX_WS: &str = "wss://stt-rt.soniox.com/transcribe-websocket";

pub async fn connect() -> Result<WebSocketStream, String> { ... }
pub fn make_config(api_key: &str, config: &VoiceConfig) -> String { ... }
```

### 1.5 pipeline.rs — Orchestration (Core)

```rust
use std::sync::{Arc, atomic::{AtomicBool, Ordering}};
use tokio::sync::{mpsc, oneshot};

/// Main service, managed boi Tauri
pub struct VoicePipeline {
    config: Arc<Mutex<VoiceConfig>>,
    state: Arc<Mutex<RecordingState>>,
    stop_signal: Arc<AtomicBool>,
    app_handle: tauri::AppHandle,
}

impl VoicePipeline {
    pub fn new(app_handle: tauri::AppHandle) -> Self { ... }

    /// Goi khi F6 Down
    pub async fn start_recording(&self) -> Result<(), String> {
        // 1. Check state != Recording
        // 2. Set state = Connecting, emit VoiceEvent::StateChanged
        // 3. Connect Soniox WebSocket
        // 4. Setup audio stream (mic -> channel -> worker -> resample)
        // 5. Set state = Recording, emit VoiceEvent::StateChanged
        // 6. Spawn tasks: send_task (PCM -> WS), recv_task (WS -> transcript)
        // 7. recv_task emits VoiceEvent::TranscriptUpdate realtime
    }

    /// Goi khi F6 Up
    pub async fn stop_recording(&self) -> Result<String, String> {
        // 1. Set stop_signal = true
        // 2. Set state = Processing, emit VoiceEvent::StateChanged
        // 3. Doi recv_task hoan thanh (final transcript)
        // 4. Paste text (arboard + enigo Ctrl+V)
        // 5. Set state = Idle, emit VoiceEvent::Finished
        // 6. Return final text
    }

    pub fn get_state(&self) -> RecordingState { ... }
    pub fn update_config(&self, config: VoiceConfig) { ... }
}
```

## 2. Tauri Commands

### commands/voice_to_text.rs

```rust
use tauri::State;
use std::sync::Mutex;
use crate::services::voice_to_text::{VoicePipeline, VoiceConfig, MicDevice};

/// Bat dau ghi am (goi khi F6 Down)
#[tauri::command]
pub async fn start_voice_recording(
    pipeline: State<'_, Mutex<VoicePipeline>>
) -> Result<(), String> {
    let pipeline = pipeline.lock().map_err(|e| e.to_string())?;
    pipeline.start_recording().await
}

/// Dung ghi am + paste (goi khi F6 Up)
#[tauri::command]
pub async fn stop_voice_recording(
    pipeline: State<'_, Mutex<VoicePipeline>>
) -> Result<String, String> {
    let pipeline = pipeline.lock().map_err(|e| e.to_string())?;
    pipeline.stop_recording().await
}

/// Lay danh sach mic
#[tauri::command]
pub fn get_mic_devices() -> Vec<MicDevice> {
    crate::services::voice_to_text::audio::list_devices()
}

/// Lay VoiceConfig hien tai
#[tauri::command]
pub fn get_voice_config(
    pipeline: State<'_, Mutex<VoicePipeline>>
) -> Result<VoiceConfig, String> {
    let pipeline = pipeline.lock().map_err(|e| e.to_string())?;
    Ok(pipeline.get_config())
}

/// Luu VoiceConfig
#[tauri::command]
pub async fn save_voice_config(
    config: VoiceConfig,
    pipeline: State<'_, Mutex<VoicePipeline>>,
    app: tauri::AppHandle,
) -> Result<(), String> {
    // 1. Validate config
    // 2. Update pipeline.config
    // 3. Save to store (tauri-plugin-store)
}
```

## 3. Frontend Components

### 3.1 VoiceSettingsTab (trong SettingsWindow.tsx)

```tsx
// Them vao SettingsWindow.tsx
const VoiceSettingsTab = () => {
  const { voiceConfig, setVoiceConfig } = useSettings();
  const [micList, setMicList] = useState<MicDevice[]>([]);

  useEffect(() => {
    invoke('get_mic_devices').then(setMicList);
  }, []);

  return (
    <div className="space-y-4">
      {/* API Key */}
      <div>
        <Label>Soniox API Key</Label>
        <Input
          type="password"
          value={voiceConfig.soniox_api_key}
          onChange={...}
        />
      </div>

      {/* Mic Selection */}
      <div>
        <Label>Microphone</Label>
        <Select value={voiceConfig.selected_mic || 'default'}>
          <SelectItem value="default">Default</SelectItem>
          {micList.map(mic => ...)}
        </Select>
      </div>

      {/* Hotkey */}
      <div>
        <Label>Hotkey (giữ để ghi âm)</Label>
        <HotkeyInput value={voiceConfig.hotkey} onChange={...} />
      </div>

      {/* Translation Toggle */}
      <div className="flex items-center gap-2">
        <Checkbox checked={voiceConfig.translation_enabled} />
        <Label>Dịch tự động</Label>
      </div>

      {/* Translation Mode */}
      {voiceConfig.translation_enabled && (
        <div>
          <Label>Chế độ dịch</Label>
          <Select value={voiceConfig.translation_mode}>
            <SelectItem value="OneWay">Một chiều (vi → en)</SelectItem>
            <SelectItem value="TwoWay">Hai chiều (vi ↔ en)</SelectItem>
          </Select>
        </div>
      )}
    </div>
  );
};
```

### 3.2 VoiceOverlay (Recording indicator)

```tsx
// src/components/VoiceOverlay.tsx
// Hien thi khi dang ghi am, dong vai tro nhu recording indicator
import { useEffect, useState } from 'react';
import { listen } from '@tauri-apps/api/event';

type RecordingState = 'Idle' | 'Connecting' | 'Recording' | 'Processing';

const VoiceOverlay = () => {
  const [state, setState] = useState<RecordingState>('Idle');
  const [transcript, setTranscript] = useState({ original: '', translated: '' });

  useEffect(() => {
    const unlisten = listen<VoiceEvent>('voice-event', (event) => {
      switch (event.payload.type) {
        case 'StateChanged':
          setState(event.payload.state);
          break;
        case 'TranscriptUpdate':
          setTranscript({
            original: event.payload.original,
            translated: event.payload.translated || '',
          });
          break;
      }
    });
    return () => { unlisten.then(f => f()); };
  }, []);

  if (state === 'Idle') return null;

  return (
    <div className="fixed bottom-4 right-4 p-4 bg-black/80 rounded-lg text-white">
      <div className="flex items-center gap-2 mb-2">
        {state === 'Recording' && <span className="animate-pulse">🔴</span>}
        {state === 'Connecting' && <span>⏳</span>}
        {state === 'Processing' && <span className="animate-spin">⚙️</span>}
        <span>{state}</span>
      </div>
      <div className="text-sm">
        <div className="text-green-400">{transcript.original}</div>
        {transcript.translated && (
          <div className="text-cyan-400">| {transcript.translated}</div>
        )}
      </div>
    </div>
  );
};
```

## 4. State Management

### 4.1 Mở rộng Settings struct

```rust
// services/settings.rs
#[derive(Debug, Clone, Serialize, Deserialize)]
pub struct Settings {
    // ...existing fields...

    // Voice-to-Text settings (NEW)
    #[serde(default)]
    pub voice: Option<VoiceConfig>,
}
```

### 4.2 SettingsContext (frontend)

```tsx
// contexts/SettingsContext.tsx
interface Settings {
  // ...existing...
  voice?: VoiceConfig;
}

interface VoiceConfig {
  soniox_api_key: string;
  selected_mic: string | null;
  hotkey: string;
  language: string;
  translation_enabled: boolean;
  translation_mode: 'OneWay' | 'TwoWay';
  target_language: string;
}
```

### 4.3 Tauri Events

Backend emit events qua `app_handle.emit("voice-event", payload)`:

| Event | Payload | Mô tả |
|-------|---------|-------|
| `StateChanged` | `{ state: RecordingState }` | Khi state thay đổi |
| `TranscriptUpdate` | `{ original, translated, is_final }` | Realtime transcript |
| `Error` | `{ message: string }` | Khi có lỗi |
| `Finished` | `{ final_text, was_translated }` | Khi hoàn tất + paste |

## 5. Event Flow Diagram

```
┌─────────────────────────────────────────────────────────────────────┐
│                         USER INTERACTION                             │
├─────────────────────────────────────────────────────────────────────┤
│  F6 Down (Win32 Hook)                    F6 Up (Win32 Hook)          │
│      │                                        │                      │
│      ▼                                        ▼                      │
│  ┌────────────────────┐               ┌────────────────────┐        │
│  │ start_voice_       │               │ stop_voice_        │        │
│  │ recording()        │               │ recording()        │        │
│  └─────────┬──────────┘               └─────────┬──────────┘        │
│            │                                    │                    │
├────────────┼────────────────────────────────────┼────────────────────┤
│            │              BACKEND               │                    │
│            ▼                                    ▼                    │
│   ┌────────────────┐                   ┌────────────────┐           │
│   │ VoicePipeline  │                   │ VoicePipeline  │           │
│   │ .start()       │                   │ .stop()        │           │
│   └───────┬────────┘                   └───────┬────────┘           │
│           │                                    │                    │
│           │ 1. Connect Soniox WS               │ 1. Set stop_signal │
│           │ 2. Start mic stream                │ 2. Wait finish     │
│           │ 3. Spawn send/recv tasks           │ 3. Paste text      │
│           │                                    │                    │
│           ▼                                    ▼                    │
│   ┌──────────────────────────────────────────────────┐             │
│   │                  AUDIO PIPELINE                   │             │
│   │  Mic(48kHz) → mono → resample(16kHz) → PCM s16le │             │
│   └───────────────────────┬──────────────────────────┘             │
│                           │                                        │
│                           ▼                                        │
│   ┌──────────────────────────────────────────────────┐             │
│   │                 SONIOX WEBSOCKET                  │             │
│   │  send PCM → receive tokens → parse transcript     │             │
│   └───────────────────────┬──────────────────────────┘             │
│                           │                                        │
│                           ▼                                        │
│                emit("voice-event", VoiceEvent)                     │
│                           │                                        │
├───────────────────────────┼────────────────────────────────────────┤
│                           │              FRONTEND                   │
│                           ▼                                        │
│              ┌─────────────────────────┐                           │
│              │ listen("voice-event")   │                           │
│              │ → VoiceOverlay.tsx      │                           │
│              │ → Update UI realtime    │                           │
│              └─────────────────────────┘                           │
└─────────────────────────────────────────────────────────────────────┘
```

## 6. Integration Steps (Phase 5)

### Bước 1: Backend core
1. Tạo `services/voice_to_text/` với tất cả files
2. Port code từ buoc-03-hotkey vào modules
3. Thêm `pub mod voice_to_text;` vào `services/mod.rs`

### Bước 2: Tauri commands
1. Tạo `commands/voice_to_text.rs`
2. Thêm `pub mod voice_to_text;` vào `commands/mod.rs`
3. Register commands trong `lib.rs`

### Bước 3: Settings integration
1. Thêm `voice: Option<VoiceConfig>` vào Settings struct
2. Update `commands/settings.rs` để load/save VoiceConfig
3. Update frontend SettingsContext

### Bước 4: Frontend components
1. Thêm VoiceSettingsTab vào SettingsWindow.tsx
2. Tạo VoiceOverlay.tsx
3. Setup event listeners

### Bước 5: Hotkey integration
1. Mở rộng Win32 hook để detect Voice hotkey (F6)
2. Hook vào existing hotkey system hoặc tách riêng

### Bước 6: Testing
1. Build + run app
2. Test ghi âm với hotkey
3. Test realtime transcript
4. Test translation + paste
5. Test error handling

## 7. Dependencies cần thêm

### Cargo.toml (src-tauri)

```toml
[dependencies]
# Audio
cpal = "0.15"
rubato = "0.16"
hound = "3.5"  # Optional: debug WAV output

# Soniox WebSocket
tokio-tungstenite = "0.26"
futures-util = "0.3"

# Clipboard + Paste
arboard = "3.4"
enigo = "0.2"

# Win32 (cho hotkey hook rieng neu can)
# Da co windows crate trong project
```

