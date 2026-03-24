# TÍNH NĂNG XÁC NHẬN: VOICE-TO-TEXT

> Ngày thu thập: 2026-03-19
> Trạng thái: ✅ ĐÃ XÁC NHẬN

---

## MÔ TẢ TỔNG QUAN

Thêm tính năng Voice-to-Text vào app AutoTrans hiện có. User bấm giữ phím tắt để ghi âm giọng nói, thả ra để chuyển thành text và dán tự động vào vị trí con trỏ.

---

## WORKFLOW CHI TIẾT

```
1. User bấm GIỮ phím tắt (ví dụ: F6)
   ↓
2. App bắt đầu ghi âm từ microphone
   ↓
3. Hiện UI indicator "🎤 Đang ghi âm..." (overlay với waveform)
   ↓
4. User nói (không giới hạn thời gian)
   ↓
5. User THẢ phím tắt
   ↓
6. App dừng ghi âm
   ↓
7. Gửi audio tới Soniox API (auto-detect ngôn ngữ)
   ↓
8. Nhận text từ Soniox
   ↓
9. KIỂM TRA voice_target_language:
   - Nếu chọn ngôn ngữ đích (vi/en/zh/...) → Dịch bằng translation API
   - Nếu chọn "Không" → Giữ nguyên text gốc
   ↓
10. Dán text vào vị trí con trỏ (giống Replace workflow)
   ↓
11. Ẩn UI indicator
```

---

## YÊU CẦU CHI TIẾT

### 1. Hotkey System
- **Loại:** Press-and-hold (bấm giữ)
- **Hành vi:** 
  - Bấm xuống → bắt đầu ghi âm
  - Giữ → tiếp tục ghi âm
  - Thả ra → dừng ghi âm + xử lý
- **Phím tắt mặc định:** F6 (có thể thay đổi trong settings)
- **Tích hợp:** Dùng hệ thống hotkey có sẵn (Win32 hoặc Plugin)

### 2. Audio Recording
- **Input:** Microphone được chọn trong settings (mặc định: mic mặc định hệ thống)
- **Format:** WAV, 16kHz sample rate (yêu cầu của Soniox)
- **Thời gian:** Không giới hạn (ghi đến khi user thả phím)
- **Xử lý:** Stream realtime hoặc ghi file tạm rồi gửi

### 3. Speech-to-Text (Soniox API)
- **API:** Soniox WebSocket API
- **Ngôn ngữ nguồn:** Auto-detect hoặc chọn trước (vi/en/zh/...)
- **Model:** Sử dụng model mặc định của Soniox
- **API Key:** Lưu trong settings (secure store)

### 4. Translation (Tùy chọn)
- **Kích hoạt:** Khi `voice_target_language` khác "Không"
- **API:** Sử dụng translation service có sẵn trong AutoTrans
- **Workflow:** Text từ Soniox → Translation API → Paste text đã dịch
- **Bỏ qua:** Khi `voice_target_language = "Không"` → Paste text gốc

### 5. UI Indicator (Overlay Window)
- **Kích thước:** 172x36px (học từ ref/Handy)
- **Nội dung:**
  - Waveform 9 thanh (hiển thị mic level realtime)
  - Text trạng thái: "Đang ghi âm..." → "Đang xử lý..." → "Đang dịch..." (nếu có)
- **Vị trí:** Giữa màn hình hoặc góc dưới phải (tùy chọn trong settings)
- **Hiển thị:** Từ khi bấm phím đến khi paste xong
- **Ẩn:** Tự động sau khi paste hoặc khi có lỗi

### 6. Text Output
- **Hành động:** Dán trực tiếp vào vị trí con trỏ
- **Cơ chế:** Sử dụng `simulate_paste` có sẵn (enigo)
- **Không cần:** Popup xem trước, lưu clipboard, confirm

### 7. Settings - Tab riêng "Voice-to-Text"
**Phân cách với config hiện tại:**
- Config translation (tab cũ): `translate_shortcut`, `replace_shortcut`, `translation_api_key`, `source_language`, `target_language`
- Config voice (tab mới): Tất cả settings dưới đây

**Config structure:**
```typescript
{
  voice_shortcut: "F6",                    // Phím tắt (dropdown/input)
  soniox_api_key: "",                      // Soniox API Key (input password)
  voice_source_language: "auto",           // Ngôn ngữ nguồn: Tự động / vi / en / zh / ...
  voice_target_language: "none",           // Ngôn ngữ đích: Không / vi / en / zh / ...
  audio_sample_rate: 16000,                // Sample rate (mặc định 16kHz)
  audio_device_id: "default",              // ID của mic (dropdown danh sách mic)
  overlay_position: "center",              // Vị trí overlay: Giữa màn hình / Góc dưới phải
  enable_voice_feature: true               // Bật/tắt tính năng
}
```

**UI Settings - Tab mới:**
- **Phím tắt**: Dropdown hoặc input (mặc định F6)
- **Soniox API Key**: Input password
- **Ngôn ngữ nguồn**: Dropdown (Tự động / Tiếng Việt / English / 中文 / ...)
- **Ngôn ngữ đích**: Dropdown (**Không** / Tiếng Việt / English / 中文 / ...)
- **Thiết bị âm thanh**: Dropdown danh sách mic (gọi backend list devices)
- **Vị trí overlay**: Dropdown (Giữa màn hình / Góc dưới phải / ...)

---

## KHÔNG YÊU CẦU

❌ Lưu file audio để nghe lại
❌ Chỉnh sửa text trước khi dán
❌ Giới hạn thời gian ghi âm
❌ Popup xem trước kết quả
❌ License check (tính năng tạm dừng phát triển)

---

## RÀNG BUỘC KỸ THUẬT

### Backend (Rust)
- Thêm dependencies: `cpal` (audio), `hound` (WAV), `tokio-tungstenite` (WebSocket)
- Tạo services: `audio.rs`, `soniox.rs`
- Tạo commands: `voice.rs`

### Frontend (React + TypeScript)
- Thêm vào `WorkflowOrchestrator.tsx`: `handleVoiceHotkey()`
- Thêm overlay window: `VoiceOverlay.tsx` (học từ ref/Handy)
- Thêm settings tab: "Voice-to-Text" với 8 config fields
- Thêm command: list audio devices

### Tích hợp
- Hotkey: Dùng Win32 hotkey system (hỗ trợ press-and-hold)
- Paste: Dùng `simulate_paste` có sẵn
- Translation: Dùng translation service có sẵn (nếu voice_target_language != "Không")
- Settings: Mở rộng `Settings` struct, tách riêng tab UI
- ❌ Bỏ qua license check

---

## THAM KHẢO

- **Overlay UI:** ref/Handy - RecordingOverlay.tsx (waveform 9 thanh, animation)
- **Audio recording:** ref/ref-voicetypr/desktop/src-tauri/src/cmd/audio.rs (cpal + hound)
- **API docs:** SPEC/Soniox API/ - tài liệu Soniox WebSocket
- **Code có sẵn:**
  - `APP/src-tauri/src/services/clipboard.rs` - simulate_paste
  - `APP/src-tauri/src/services/hotkey_winhotkeys.rs` - Win32 hotkey
  - `APP/src-tauri/src/services/translation.rs` - translation service (tái sử dụng)

---

## XÁC NHẬN

✅ **Đã xác nhận bởi:** User
✅ **Ngày khóa:** 2026-03-19 (cập nhật lần 2)
✅ **Trạng thái:** Đã khóa — sẵn sàng Phase 2 (Thử nghiệm)

