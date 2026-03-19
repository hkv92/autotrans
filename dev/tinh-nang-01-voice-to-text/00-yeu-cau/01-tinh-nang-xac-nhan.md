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
3. Hiện UI indicator "🎤 Đang ghi âm..."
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
9. Dán text trực tiếp vào vị trí con trỏ (giống Replace workflow)
   ↓
10. Ẩn UI indicator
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
- **Input:** Microphone mặc định của hệ thống
- **Format:** WAV, 16kHz sample rate (yêu cầu của Soniox)
- **Thời gian:** Không giới hạn (ghi đến khi user thả phím)
- **Xử lý:** Stream realtime hoặc ghi file tạm rồi gửi

### 3. Speech-to-Text (Soniox API)
- **API:** Soniox WebSocket API
- **Ngôn ngữ:** Auto-detect (Soniox tự nhận diện)
- **Model:** Sử dụng model mặc định của Soniox
- **API Key:** Lưu trong settings (secure store)

### 4. UI Indicator
- **Hiển thị:** Khi đang ghi âm
- **Nội dung:** "🎤 Đang ghi âm..." hoặc tương tự
- **Vị trí:** 
  - Option 1: Icon trên system tray (đổi màu đỏ)
  - Option 2: Popup nhỏ always-on-top
  - Option 3: Cả hai
- **Ẩn:** Ngay sau khi dán text xong

### 5. Text Output
- **Hành động:** Dán trực tiếp vào vị trí con trỏ
- **Cơ chế:** Sử dụng `simulate_paste` có sẵn (enigo)
- **Không cần:** Popup xem trước, lưu clipboard, confirm

### 6. Settings
Thêm vào Settings window:
- `voice_shortcut`: Phím tắt voice (mặc định: F6)
- `soniox_api_key`: API key của Soniox
- `voice_sample_rate`: Sample rate (mặc định: 16000)
- `show_recording_indicator`: Bật/tắt UI indicator

---

## KHÔNG YÊU CẦU

❌ Lưu file audio để nghe lại
❌ Chỉnh sửa text trước khi dán
❌ Chọn ngôn ngữ thủ công (dùng auto-detect)
❌ Hỗ trợ nhiều mic (chỉ dùng mic mặc định)
❌ Giới hạn thời gian ghi âm
❌ Popup xem trước kết quả

---

## RÀNG BUỘC KỸ THUẬT

### Backend (Rust)
- Thêm dependencies: `cpal` (audio), `hound` (WAV), `tokio-tungstenite` (WebSocket)
- Tạo services: `audio.rs`, `soniox.rs`
- Tạo commands: `voice.rs`

### Frontend (React + TypeScript)
- Thêm vào `WorkflowOrchestrator.tsx`: `handleVoiceHotkey()`
- Thêm component: `RecordingIndicator.tsx` (UI indicator)
- Thêm settings: voice hotkey, Soniox API key

### Tích hợp
- Hotkey: Dùng Win32 hotkey system (hỗ trợ press-and-hold)
- Paste: Dùng `simulate_paste` có sẵn
- Settings: Mở rộng `Settings` struct

---

## THAM KHẢO

- **Dự án tương tự:** VoiceTypr (ref-voicetypr) - đã có audio recording với cpal
- **API docs:** `SPEC/Soniox API/` - tài liệu Soniox WebSocket
- **Code có sẵn:** 
  - `APP/src-tauri/src/services/clipboard.rs` - simulate_paste
  - `APP/src-tauri/src/services/hotkey_winhotkeys.rs` - Win32 hotkey
  - `ref/ref-voicetypr/desktop/src-tauri/src/cmd/audio.rs` - audio recording

---

## XÁC NHẬN

✅ **Đã xác nhận bởi:** User
✅ **Ngày khóa:** 2026-03-19
✅ **Trạng thái:** Sẵn sàng chuyển sang Phase 1

