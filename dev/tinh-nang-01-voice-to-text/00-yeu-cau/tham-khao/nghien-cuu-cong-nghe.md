# NGHIÊN CỨU CÔNG NGHỆ - VOICE-TO-TEXT

> Ngày: 2026-03-19
> Phase: 0 - Chuẩn bị (BƯỚC 0.5)

---

## 1. AUDIO RECORDING

### Vấn đề cần giải quyết
- Ghi âm từ microphone với format 16kHz, mono, WAV
- Liệt kê danh sách mic để user chọn trong settings
- Stream audio realtime hoặc ghi file tạm
- Tính toán mic level để hiển thị waveform

### So sánh giải pháp

| Tiêu chí | cpal | rodio | portaudio-rs |
|----------|------|-------|--------------|
| **Cross-platform** | ✅ Win/Mac/Linux | ✅ Win/Mac/Linux | ✅ Win/Mac/Linux |
| **Input recording** | ✅ Có | ❌ Chỉ playback | ✅ Có |
| **List devices** | ✅ `host.devices()` | ❌ Không | ✅ Có |
| **Sample rate control** | ✅ Config linh hoạt | ❌ | ✅ Có |
| **WAV writing** | ⚠️ Cần `hound` | ⚠️ Cần thư viện khác | ⚠️ Cần thư viện khác |
| **Mic level** | ✅ Đọc từ callback | ❌ | ✅ Có |
| **Tài liệu** | ✅ Tốt | ✅ Tốt | ⚠️ Ít |
| **Cộng đồng** | ✅ Lớn | ✅ Lớn | ⚠️ Nhỏ |
| **Tham khảo** | ✅ VoiceTypr, Handy | ❌ | ❌ |

### Quyết định: **cpal + hound**

**Lý do:**
- ✅ Đã được dùng trong VoiceTypr và Handy (có code tham khảo)
- ✅ Hỗ trợ đầy đủ: list devices, recording, sample rate config, mic level
- ✅ Kết hợp `hound` để ghi WAV file dễ dàng
- ✅ Cộng đồng lớn, tài liệu tốt

**Dependencies:**
```toml
cpal = "0.15"
hound = "3.5"
```

**Code tham khảo:**
- `ref/ref-voicetypr/desktop/src-tauri/src/cmd/audio.rs` - get_audio_devices(), start_record()
- `ref/Handy/src-tauri/src/managers/audio.rs` - audio recording + mic level

---

## 2. WEBSOCKET CLIENT

### Vấn đề cần giải quyết
- Kết nối WebSocket tới Soniox API: `wss://stt-rt.soniox.com/transcribe-websocket`
- Gửi config JSON + stream audio binary
- Nhận text tokens realtime (JSON messages)
- Xử lý lỗi: network timeout, API error, invalid API key

### So sánh giải pháp

| Tiêu chí | tokio-tungstenite | tungstenite | async-tungstenite |
|----------|-------------------|-------------|-------------------|
| **Async support** | ✅ Tokio | ❌ Sync only | ✅ async-std/tokio |
| **Binary frames** | ✅ Có | ✅ Có | ✅ Có |
| **JSON messages** | ✅ Có | ✅ Có | ✅ Có |
| **TLS support** | ✅ `native-tls` | ✅ Có | ✅ Có |
| **Error handling** | ✅ Tốt | ✅ Tốt | ✅ Tốt |
| **Tích hợp Tauri** | ✅ Dùng tokio có sẵn | ⚠️ Blocking | ✅ Cần async-std |
| **Tài liệu** | ✅ Tốt | ✅ Tốt | ⚠️ Ít hơn |
| **Cộng đồng** | ✅ Lớn | ✅ Lớn | ⚠️ Nhỏ hơn |

### Quyết định: **tokio-tungstenite**

**Lý do:**
- ✅ Tauri đã dùng tokio runtime → tích hợp tự nhiên
- ✅ Async/await → không block UI thread
- ✅ Hỗ trợ đầy đủ: binary frames, JSON, TLS
- ✅ Cộng đồng lớn, tài liệu tốt

**Dependencies:**
```toml
tokio-tungstenite = { version = "0.21", features = ["native-tls"] }
serde_json = "1.0"
```

**Protocol tham khảo:**
- `SPEC/Soniox API/WebSocket-API-_-Soniox-Speech-AI-Docs.md`
- `SPEC/Soniox API/Real-time-transcription-_-Soniox-Speech-AI-Docs.md`

---

## 3. OVERLAY WINDOW

### Vấn đề cần giải quyết
- Hiển thị overlay 172x36px, always-on-top
- Waveform 9 bars với animation smooth
- 3 trạng thái: recording, transcribing, translating (nếu có)
- Vị trí: center hoặc bottom-right (tùy settings)

### So sánh giải pháp

| Tiêu chí | Tauri window | System tray | Native overlay |
|----------|--------------|-------------|----------------|
| **Always-on-top** | ✅ Config trong tauri.conf.json | ❌ Không | ✅ Cần native code |
| **Custom UI** | ✅ React component | ⚠️ Giới hạn | ✅ Phức tạp |
| **Animation** | ✅ CSS + React | ❌ | ✅ Phức tạp |
| **Cross-platform** | ✅ Win/Mac/Linux | ✅ Win/Mac/Linux | ⚠️ Khác nhau |
| **Tích hợp Tauri** | ✅ Native | ✅ Plugin | ⚠️ Cần FFI |
| **Tham khảo** | ✅ Handy | ❌ | ❌ |

### Quyết định: **Tauri window riêng**

**Lý do:**
- ✅ Handy đã dùng cách này thành công
- ✅ Dễ implement: chỉ cần thêm window config + React component
- ✅ Tái sử dụng code: học từ `ref/Handy/src/overlay/RecordingOverlay.tsx`
- ✅ Cross-platform tự động

**Config:**
```json
{
  "label": "voice-overlay",
  "title": "Recording",
  "url": "voice-overlay.html",
  "width": 172,
  "height": 36,
  "visible": false,
  "decorations": false,
  "alwaysOnTop": true,
  "skipTaskbar": true,
  "transparent": true
}
```

**Code tham khảo:**
- `ref/Handy/src/overlay/RecordingOverlay.tsx` - Component với waveform
- `ref/Handy/src/overlay/RecordingOverlay.css` - Styling

---

## 4. HOTKEY SYSTEM

### Vấn đề cần giải quyết
- Press-and-hold hotkey (F6 mặc định)
- Detect keydown → start recording
- Detect keyup → stop recording
- Tùy chỉnh phím tắt trong settings

### So sánh giải pháp

| Tiêu chí | Win32 (win-hotkeys) | Tauri plugin | rdev |
|----------|---------------------|--------------|------|
| **Press-and-hold** | ✅ Có | ❌ Không | ✅ Có |
| **Windows** | ✅ Native | ✅ Có | ✅ Có |
| **macOS** | ❌ Không | ✅ Có | ✅ Có |
| **Linux** | ❌ Không | ✅ Có | ✅ Có |
| **Đã có trong app** | ✅ Có sẵn | ✅ Có sẵn | ❌ Chưa |
| **Tham khảo** | ✅ AutoTrans | ✅ AutoTrans | ✅ Handy |

### Quyết định: **Win32 (win-hotkeys) + Tauri plugin fallback**

**Lý do:**
- ✅ App đã có cả 2 hệ thống hotkey
- ✅ Win32 hỗ trợ press-and-hold (cần cho voice recording)
- ✅ Tauri plugin làm fallback cho macOS/Linux (nếu cần)
- ✅ Không cần thêm dependency mới

**Code có sẵn:**
- `APP/src-tauri/src/services/hotkey_winhotkeys.rs` - Win32 implementation
- `APP/src-tauri/src/lib.rs` - Hotkey manager initialization

---

## TÓM TẮT QUYẾT ĐỊNH

| Component | Giải pháp | Dependencies |
|-----------|-----------|--------------|
| Audio recording | cpal + hound | `cpal = "0.15"`, `hound = "3.5"` |
| WebSocket client | tokio-tungstenite | `tokio-tungstenite = "0.21"` |
| Overlay UI | Tauri window | Không cần thêm |
| Hotkey | Win32 + Plugin | Đã có sẵn |
| Translation | Service có sẵn | Đã có sẵn |

**Tổng cộng cần thêm:** 3 dependencies (cpal, hound, tokio-tungstenite)

