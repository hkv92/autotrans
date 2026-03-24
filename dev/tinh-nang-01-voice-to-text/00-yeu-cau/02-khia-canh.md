# KHÍA CẠNH VẬN HÀNH: VOICE-TO-TEXT

> Ngày phân tích: 2026-03-19
> Trạng thái: ✅ ĐÃ XÁC NHẬN

---

## KẾT QUẢ PHỎNG VẤN

| # | Khía cạnh | Kết quả | Ghi chú |
|---|-----------|---------|---------|
| 1 | Vòng đời chạy | ✅ Đã phân tích | Kích hoạt thủ công (press-and-hold hotkey) |
| 2 | Công việc nền | ✅ Cần | Gửi audio + chờ Soniox trả kết quả (vài giây) |
| 3 | Nhiều bước | ✅ Cần | 4 bước: Ghi âm → Gửi Soniox → Nhận text → Dán |
| 4 | Gọi API ngoài | ✅ Cần | Soniox WebSocket API |
| 5 | Lưu dữ liệu | ❌ Không cần | Không lưu audio/text, chỉ dán trực tiếp |
| 6 | UI realtime | ✅ Cần | Overlay với biểu đồ sóng âm + trạng thái |
| 7 | Hủy giữa chừng | ❌ Không cần | Một khi thả phím thì phải đợi xong |
| 8 | Lịch tự động | ❌ Không cần | Chỉ kích hoạt thủ công |
| 9 | Lịch sử + thống kê | ❌ Không cần | Không lưu lịch sử |
| 10 | Xử lý lỗi | ✅ Cần | Toast notification ngắn gọn, không phân loại |

---

## CHI TIẾT TỪNG KHÍA CẠNH

### 1. Vòng đời chạy

**Workflow:**
```
User bấm GIỮ phím tắt (F6)
  ↓
Bắt đầu ghi âm + hiện overlay
  ↓
User nói (không giới hạn thời gian)
  ↓
User THẢ phím tắt
  ↓
Dừng ghi âm + đổi overlay sang "Đang xử lý..."
  ↓
Gửi audio tới Soniox
  ↓
Nhận text
  ↓
Dán vào vị trí con trỏ
  ↓
Ẩn overlay
```

**Kích hoạt:** Press-and-hold hotkey (Win32 hotkey system)

---

### 2. Công việc nền

**Thời gian xử lý:** Vài giây (tùy độ dài audio)

**UI trong lúc chờ:**
- Overlay đổi từ "🎤 + waveform" → "⏳ Đang xử lý..."
- Text "Đang xử lý..." có animation pulse (học từ Handy)

**Không block:** User vẫn làm việc bình thường, overlay always-on-top

---

### 3. Nhiều bước nối tiếp

**Pipeline:**
1. **Ghi âm:** Mic → WAV buffer (16kHz)
2. **Gửi API:** WAV → Soniox WebSocket
3. **Nhận kết quả:** Soniox → Text
4. **Dán:** Text → Clipboard → Simulate Paste

**Xử lý lỗi giữa bước:** Nếu bước nào lỗi → dừng pipeline, hiện toast, ẩn overlay

---

### 4. Gọi API ngoài (Soniox)

**API:** Soniox WebSocket
**Endpoint:** `wss://stt-rt.soniox.com/transcribe-websocket`
**Auth:** API key trong header
**Format:** Audio stream 16kHz PCM

**Lỗi có thể xảy ra:**
- API key chưa cấu hình
- API key sai/hết hạn
- Network timeout
- Soniox trả lỗi (quota, server error)
- Text rỗng (không nhận diện được)

**Xử lý lỗi:** Toast notification ngắn gọn, không retry tự động

---

### 6. UI realtime

**Overlay window:**
- **Kích thước:** 172x36px (học từ Handy)
- **Vị trí:** Center màn hình, always-on-top
- **Background:** Đen mờ (#000000cc), border-radius 18px
- **Nội dung:**
  - **Khi ghi âm:** Icon mic + Biểu đồ sóng âm (9 bars)
  - **Khi xử lý:** Icon transcription + Text "Đang xử lý..." (pulse animation)

**Biểu đồ sóng âm:**
- 9 bars, mỗi bar 6px width, gap 3px
- Height thay đổi theo mic level (4px → 20px)
- Smooth transition (70% prev + 30% new)
- Opacity thay đổi theo level

**Tham khảo:** `ref/Handy/src/overlay/RecordingOverlay.tsx`

---

### 7. Cài đặt người dùng (Settings)

**Có cần:** ✅ CÓ

**Lý do:**
- Tính năng mới cần nhiều config: phím tắt, API key, ngôn ngữ, thiết bị âm thanh, vị trí overlay
- Cần tách riêng tab "Voice-to-Text" để phân biệt với config translation hiện tại

**Thiết kế:**
- **Tab mới:** "Voice-to-Text" (tách khỏi tab Translation)
- **8 config fields:**
  1. `voice_shortcut`: Phím tắt (dropdown/input, mặc định F6)
  2. `soniox_api_key`: Soniox API Key (input password)
  3. `voice_source_language`: Ngôn ngữ nguồn (dropdown: Tự động / vi / en / zh / ...)
  4. `voice_target_language`: Ngôn ngữ đích (dropdown: **Không** / vi / en / zh / ...)
  5. `audio_sample_rate`: Sample rate (mặc định 16000, ẩn hoặc advanced)
  6. `audio_device_id`: Thiết bị âm thanh (dropdown danh sách mic từ backend)
  7. `overlay_position`: Vị trí overlay (dropdown: Giữa màn hình / Góc dưới phải)
  8. `enable_voice_feature`: Bật/tắt tính năng (toggle)

**Phân cách với config hiện tại:**
- Config translation (tab cũ): `translate_shortcut`, `replace_shortcut`, `translation_api_key`, `source_language`, `target_language`
- Config voice (tab mới): Tất cả `voice_*` prefix

**Workflow logic:**
- Nếu `voice_target_language != "Không"` → Sau khi nhận text từ Soniox, gọi translation service → paste text đã dịch
- Nếu `voice_target_language == "Không"` → Paste text gốc từ Soniox

---

### 10. Xử lý lỗi

**Các loại lỗi:**

| Lỗi | Thông báo | Hành động |
|-----|-----------|-----------|
| Không tìm thấy mic | "Không tìm thấy microphone" | Dừng, ẩn overlay |
| API key chưa cấu hình | "Chưa cấu hình Soniox API key" | Dừng, mở settings |
| API key sai | "Soniox API key không hợp lệ" | Dừng, ẩn overlay |
| Network timeout | "Không kết nối được Soniox" | Dừng, ẩn overlay |
| Soniox error | "Lỗi xử lý giọng nói" | Dừng, ẩn overlay |
| Text rỗng | "Không nhận diện được giọng nói" | Dừng, ẩn overlay |

**UI thông báo:** Toast notification (dùng `sonner` có sẵn trong app)

**Không phân loại:** Tất cả lỗi đều dừng ngay, không retry

---

## QUYẾT ĐỊNH THIẾT KẾ

### 1. Overlay Window
- **Tạo window riêng** trong `tauri.conf.json` (label: "voice-overlay")
- **Học từ Handy:** RecordingOverlay component + CSS
- **Sự khác biệt:** Không có nút Cancel (user không cần hủy)

### 2. Hotkey System
- **Dùng Win32 hotkey** (hỗ trợ press-and-hold)
- **Event:** `keydown` → start recording, `keyup` → stop recording
- **Tích hợp:** Mở rộng `hotkey_winhotkeys.rs` có sẵn

### 3. Audio Recording
- **Dùng `cpal`** (học từ ref-voicetypr)
- **Format:** 16kHz, mono, PCM
- **Buffer:** Stream realtime hoặc ghi file tạm

### 4. Soniox Client
- **WebSocket:** `tokio-tungstenite`
- **Protocol:** Theo docs trong `SPEC/Soniox API/`
- **Auto-detect language:** Không gửi language code

### 5. Mic Level Visualization
- **Emit event:** Backend → Frontend mỗi 50ms
- **Event name:** `mic-level`
- **Payload:** `Vec<f32>` (16 values, frontend chỉ dùng 9)
- **Smooth:** Frontend smooth bằng công thức `prev * 0.7 + new * 0.3`

---

## THAM KHẢO

- **Handy overlay:** `ref/Handy/src/overlay/RecordingOverlay.tsx`
- **VoiceTypr audio:** `ref/ref-voicetypr/desktop/src-tauri/src/cmd/audio.rs`
- **Soniox docs:** `SPEC/Soniox API/`
- **Code có sẵn:**
  - `APP/src-tauri/src/services/hotkey_winhotkeys.rs` - Win32 hotkey
  - `APP/src-tauri/src/services/clipboard.rs` - simulate_paste
  - `APP/src/components/ui/sonner.tsx` - Toast notification

