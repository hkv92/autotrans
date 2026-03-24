# KINH NGHIỆM TÍNH NĂNG: VOICE-TO-TEXT

> Ghi lại SAU MỖI LẦN TEST — dù pass hay fail. Đánh số liên tục, không xóa.

---

## CÁCH ĐỌC FILE NÀY

- Mỗi mục = 1 lần test hoặc 1 bài học
- Đánh số liên tục (#001, #002, ...)
- Tag để dễ tìm (xem bảng giải thích bên dưới)
- Đường dẫn tới file KET-QUA liên quan

### Giải thích tag:

| Tag | Khi nào dùng | Ví dụ |
|-----|-------------|-------|
| `[PASS]` | Sub-module/module test thành công | Record audio pass với cpal |
| `[FAIL]` | Test thất bại (ghi lý do + cách fix) | WebSocket timeout vì thiếu API key |
| `[MẸO]` | Tip/trick phát hiện trong quá trình làm | Dùng 16kHz sample rate cho Soniox |
| `[CẢNH BÁO]` | Bẫy cần tránh, dễ mắc lại | Không dùng &str[..N] với UTF-8 |
| `[QUYẾT ĐỊNH]` | Chọn giải pháp/tech/hướng đi | Chọn cpal thay vì rodio |
| `[SO-SANH]` | Kết luận sau khi so sánh A/B nhiều giải pháp | cpal vs rodio vs portaudio |
| `[NGHIEN-CUU]` | Bài học từ nghiên cứu công nghệ mới | Soniox WebSocket protocol |

---

## DANH SÁCH KINH NGHIỆM

### #001 — Tạo cấu trúc thư mục Phase 0
- **Ngày:** 2026-03-19
- **Tag:** [QUYẾT ĐỊNH]
- **Module:** Phase 0 - Chuẩn bị
- **Kết quả:** ✅ PASS
- **Bài học:** Tạo cấu trúc theo mẫu MAU-CAU-TRUC.md (kịch bản thêm tính năng)
- **Chi tiết:** Tạo thư mục `dev/tinh-nang-01-voice-to-text/` với các file TIEN-DO.md, CAY-TINH-NANG.md, KINH-NGHIEM.md
- **Tham khảo:** `TIEN-DO.md`

### #002 — Nghiên cứu công nghệ: chọn stack
- **Ngày:** 2026-03-19
- **Tag:** [NGHIEN-CUU] [SO-SANH]
- **Module:** Phase 0 - Chuẩn bị (BƯỚC 0.5)
- **Kết quả:** ✅ PASS
- **Bài học:** So sánh 2-3 giải pháp cho mỗi component, chọn dựa trên: có code tham khảo sẵn, tích hợp tốt với stack hiện tại, cộng đồng lớn
- **Chi tiết:**
  - Audio: cpal + hound (VoiceTypr + Handy đều dùng)
  - WebSocket: tokio-tungstenite (Tauri đã dùng tokio)
  - Overlay: Tauri window riêng (Handy đã dùng thành công)
  - Hotkey: Win32 có sẵn (hỗ trợ press-and-hold)
  - Soniox endpoint đúng: `wss://stt-rt.soniox.com/transcribe-websocket`
- **Tham khảo:** `00-yeu-cau/tham-khao/nghien-cuu-cong-nghe.md`

### #003 — mod-01 sub-01: List devices (cpal WASAPI)
- **Ngày:** 2026-03-19
- **Tag:** [PASS] [CẢNH BÁO]
- **Module:** mod-01 Audio Recording
- **Kết quả:** ✅ PASS
- **Bài học:** cpal WASAPI trên Windows chỉ thấy ít device (1 input, 1 output). Khác hẳn Python sounddevice qua MME thấy 15 devices. Không phải lỗi — WASAPI chỉ expose device thật.
- **Tham khảo:** `01-thu-nghiem/mod-01-audio-recording/_output/01-list-devices.txt`

### #004 — mod-01 sub-02+03: Mic native config phải dùng đúng
- **Ngày:** 2026-03-19
- **Tag:** [FAIL] [MẸO]
- **Module:** mod-01 Audio Recording
- **Kết quả:** ❌ FAIL lần 1 → ✅ PASS lần 2
- **Bài học:** Mic Realtek WASAPI chỉ hỗ trợ 48000Hz stereo (2ch). Hardcode 16000Hz hoặc mono (1ch) → `StreamConfigNotSupported`. Phải dùng `device.default_input_config()` lấy native rate + native channels, rồi downsample + mix mono trong callback.
- **Chi tiết:**
  - Lần 1: hardcode 16000Hz → fail
  - Lần 2: hardcode 48000Hz + 1ch → vẫn fail (mic chỉ hỗ trợ 2ch)
  - Lần 3: dùng native rate + native channels → pass
  - Pattern đúng: ghi ở native config → downsample frame-based (lấy mỗi frame thứ N) → mix channels thành mono
- **Tham khảo:** `01-thu-nghiem/mod-01-audio-recording/_output/02-record-info.txt`, `03-start-stop-info.txt`

### #005 — mod-01: Module Audio Recording hoàn thành
- **Ngày:** 2026-03-19
- **Tag:** [PASS]
- **Module:** mod-01 Audio Recording (3/3 sub)
- **Kết quả:** ✅ PASS
- **Bài học:** cpal + hound hoạt động tốt cho recording pipeline. Pattern: native config → downsample → mix mono → WAV 16kHz. Mic level 16-band với smoothing 70/30 cho visualizer mượt.
- **Tham khảo:** `01-thu-nghiem/mod-01-audio-recording/src/main.rs`

### #006 — mod-01 tối ưu: áp dụng Handy patterns
- **Ngày:** 2026-03-19
- **Tag:** [PASS] [MẸO]
- **Module:** mod-01 Audio Recording (tối ưu)
- **Kết quả:** ✅ PASS (3/3 sub-test)
- **Bài học:** Rewrite toàn bộ mod-01 áp dụng 5 pattern từ Handy:
  1. `get_preferred_config()` — thử 16kHz trước, fallback native. Mic Realtek chỉ hỗ trợ 48kHz nên fallback.
  2. `build_stream<T>` generic — hỗ trợ U8/I8/I16/I32/F32 qua `FromSample<T>`, không hardcode F32.
  3. Channel + worker thread — callback chỉ gửi audio qua `mpsc::channel`, xử lý nặng (resample, WAV write, mic level) trong worker thread riêng. Không lock mutex trong callback.
  4. `FrameResampler` dùng `rubato::FftFixedIn<f32>` — chunk 1024, chất lượng FFT thay vì skip-every-Nth naive downsample.
  5. `AudioChunk` enum (`Samples`/`EndOfStream`) + `AtomicBool` stop flag — clean shutdown pattern.
- **Chi tiết:**
  - Sub-02: 93.6 KB (3s), pipeline callback→channel→worker→rubato→WAV
  - Sub-03: 155.7 KB (5s), thêm mic level 16-band trong worker thread
  - Kích thước file tương đương bản cũ → rubato FFT không thêm/bớt samples đáng kể
- **Tham khảo:** `01-thu-nghiem/mod-01-audio-recording/src/main.rs`, `ref/Handy/src-tauri/src/audio_toolkit/audio/recorder.rs`

### #007 — mod-02: Soniox Integration hoàn thành (3/3 sub)
- **Ngày:** 2026-03-19
- **Tag:** [PASS] [MẸO]
- **Module:** mod-02 Soniox Integration
- **Kết quả:** ✅ PASS (3/3 sub-test)
- **Bài học:**
  1. Soniox WebSocket protocol đơn giản: connect → send config JSON → send binary PCM → send empty frame → nhận tokens → finished
  2. Sub-01 (connect): gửi config rồi empty frame ngay → Soniox trả error 400 "No audio received" — đây là expected behavior, không phải lỗi thật
  3. Sub-02 (stream): dùng `tokio::sync::mpsc` bridge giữa worker thread (std) và tokio task (async). Worker `blocking_send()`, tokio task `recv().await`
  4. Sub-03 (transcript): chạy song song send task + receive task. Tokens có `is_final` phân biệt text đã xác nhận vs đang thay đổi. Hiển thị realtime bằng ANSI color (green=final, gray=non-final)
  5. Audio pipeline: mic 48kHz stereo → mono mix → rubato FFT resample 16kHz → f32→PCM s16le → binary WS frame. 5s audio = 235 chunks, 156KB
  6. Soniox nhận dạng tiếng Việt tốt: "Xin chào, xin chào, xin chào." — chính xác 100%
- **Chi tiết:**
  - Sub-01: WS 101 Switching Protocols, 2 responses (1 empty + 1 error 400)
  - Sub-02: 235 chunks, 156.3 KB, Soniox xử lý 5040ms audio
  - Sub-03: 7s ghi âm, realtime token display, final text chính xác
- **Tham khảo:** `01-thu-nghiem/mod-02-soniox-integration/src/main.rs`

### #008 — mod-03: Workflow Integration hoàn thành (3/3 sub)
- **Ngày:** 2026-03-19
- **Tag:** [PASS] [MẸO]
- **Module:** mod-03 Workflow Integration
- **Kết quả:** ✅ PASS (3/3 sub-test)
- **Bài học:**
  1. Win32 low-level keyboard hook (`WH_KEYBOARD_LL`) detect press-and-hold chính xác: `WM_KEYDOWN` (không repeat) → `WM_KEYUP` cho F6, ESC qua `PostQuitMessage` thoát message loop
  2. Console animation đủ để test 3 trạng thái overlay (recording waveform, processing dots, done) — không cần Tauri window ở phase thử nghiệm
  3. Clipboard flow: `arboard::Clipboard` set text → tạo instance mới để verify (đảm bảo đọc fresh) → `enigo` simulate Ctrl+V (Press Ctrl → 50ms → Click V → 50ms → Release Ctrl → 50ms)
  4. Luôn save/restore clipboard cũ khi test — tránh mất dữ liệu user
  5. Rust edition 2024 biến `static mut` thành error (không chỉ warning) — dùng edition 2021 cho test project đơn giản
- **Chi tiết:**
  - Sub-01: F6 hold 4433ms, 1 press/1 release, detect đúng
  - Sub-02: 3s recording + 2s processing + done, tổng >5s
  - Sub-03: Set/verify clipboard khớp 100%, Ctrl+V simulate OK
- **Tham khảo:** `01-thu-nghiem/mod-03-workflow-integration/src/main.rs`

### #009 — mod-04: Translation hoàn thành (2/2 sub) — Soniox built-in
- **Ngày:** 2026-03-19
- **Tag:** [PASS] [MẸO]
- **Module:** mod-04 Translation
- **Kết quả:** ✅ PASS (2/2 sub-test)
- **Bài học:**
  1. Soniox có translation built-in — chỉ cần thêm field `translation` vào config JSON, không cần gọi API dịch riêng (Google Translate)
  2. One-way: `{"type": "one_way", "target_language": "en"}` — dịch tất cả ngôn ngữ sang target. Token có `translation_status: "translation"` + `language: "en"`
  3. Two-way: `{"type": "two_way", "language_a": "vi", "language_b": "en"}` — dịch vi→en và en→vi. Token có `translation_status: "original"` (text gốc) hoặc `"translation"` (text đã dịch)
  4. Cần `enable_language_identification: true` để Soniox detect ngôn ngữ nói
  5. Translation tokens không có timestamps (chỉ original tokens có)
  6. Dịch xảy ra mid-sentence — latency thấp, tokens stream realtime
  7. Ưu điểm so với Google Translate: không cần API call riêng, latency thấp hơn, unified token stream
- **Chi tiết:**
  - Sub-01 (one-way): "Xin chào, xin chào" → "Hello, hello." — 10 original + 5 translation tokens
  - Sub-02 (two-way): "Xin chào. Chào bạn, bạn khỏe không?" → "Hello. Hi, how are you? Are you okay?" — 24 original + 15 translation tokens
- **Tham khảo:** `01-thu-nghiem/mod-04-translation/src/main.rs`, `SPEC/Soniox API/Real-time-translation-_-Soniox-Speech-AI-Docs.md`

### #010 — mod-05 sub-01: Voice Config Struct (10/10 PASS)
- **Ngày:** 2026-03-23
- **Tag:** [PASS]
- **Module:** mod-05 Settings UI > sub-01
- **Kết quả:** ✅ PASS (10/10 tests)
- **Bài học:**
  1. `VoiceConfig` struct với serde `snake_case` — `translation_mode: "one_way"` / `"two_way"` serialize đúng
  2. Validate API key: check empty → length >= 32 → all hex chars — 3 lớp bảo vệ đơn giản, đủ dùng
  3. `SUPPORTED_LANGUAGES` const array `&[(&str, &str)]` — dễ mở rộng, validate O(n) chấp nhận được với 8 ngôn ngữ
  4. Save/load JSON: `serde_json::to_string_pretty` → `fs::write` → `fs::read_to_string` → `serde_json::from_str` — round-trip hoàn hảo
  5. Dùng `std::env::temp_dir()` cho test file tạm — không để lại rác, cleanup sau test
- **Tham khảo:** `01-thu-nghiem/mod-05-settings-ui/src/main.rs`, `_tham-khao/mod05-sub01.pass.rs`

### #011 — mod-05 sub-02: Settings Tab UI (6/6 PASS)
- **Ngày:** 2026-03-23
- **Tag:** [PASS]
- **Module:** mod-05 Settings UI > sub-02
- **Kết quả:** ✅ PASS (6/6 tests)
- **Bài học:**
  1. Console menu dùng Unicode box-drawing + ANSI color: `┌─┐│└─┘` + `\x1b[36m` (cyan) — render đúng trên Windows Terminal
  2. Khi translation disabled → hide fields Mode và Target lang — logic điều kiện UI đơn giản, không cần state machine
  3. API key display: chỉ show 8 ký tự đầu + "..." — bảo vệ key, user vẫn nhận ra key nào đang dùng
  4. Simulate 5 thay đổi tuần tự + verify tất cả — pattern test mutation workflow hiệu quả
  5. Validate trước khi save: check empty key trả lỗi ngay, không để lưu config không hợp lệ
- **Tham khảo:** `01-thu-nghiem/mod-05-settings-ui/src/main.rs`

### #012 — mod-05 sub-03: Mic List Dropdown (6/6 PASS)
- **Ngày:** 2026-03-23
- **Tag:** [PASS] [MẸO]
- **Module:** mod-05 Settings UI > sub-03
- **Kết quả:** ✅ PASS (6/6 tests)
- **Bài học:**
  1. cpal list devices từ Settings UI context: 2 items — entry "Default" (virtual, hardcode) + "Microphone Array (Realtek(R) Audio)" (48kHz 2ch)
  2. Pattern dropdown: luôn thêm "Default (he thong tu chon)" vào vị trí đầu danh sách — user có fallback nếu không biết chọn mic nào
  3. `MicDevice` struct lưu đủ info: `index`, `name`, `is_default`, `sample_rate`, `channels` — đủ để UI render + lưu vào config
  4. Chọn mic bằng `name` (không phải index) — ổn định hơn vì index có thể thay đổi khi cắm/rút thiết bị
  5. Refresh list (gọi lại `list_mic_devices()`) cho kết quả nhất quán — không cache, luôn query OS mới
- **Tham khảo:** `01-thu-nghiem/mod-05-settings-ui/src/main.rs`, `_tham-khao/mod05-sub01.pass.rs`

### #013 — buoc-01: Tích hợp Audio + Soniox (PASS)
- **Ngày:** 2026-03-23
- **Tag:** [PASS]
- **Module:** tich-hop > buoc-01-audio-soniox
- **Kết quả:** ✅ PASS
- **Bài học:**
  1. Gộp mod-01 (audio pipeline) + mod-02 (Soniox WS) thành 1 file 339 dòng — clean, không phình
  2. Pattern 3 tầng: mic callback → `mpsc::channel` → worker thread (rubato resample) → `tokio::sync::mpsc` → send task (WS binary) — tách async/sync rõ ràng
  3. Chạy song song send task + recv task bằng `tokio::spawn` — không cần `select!`, đợi cả 2 bằng `.await`
  4. Ghi âm 7s tự động dùng `tokio::time::sleep` + `AtomicBool` stop flag — đơn giản hơn hotkey ở phase này
  5. Mic Realtek 48kHz 2ch → resample 16kHz mono → 112K samples, 219KB PCM → Soniox nhận dạng "Xin chào" chính xác
- **Tham khảo:** `01-thu-nghiem/tich-hop/buoc-01-audio-soniox/src/main.rs`

### #014 — buoc-02: Tích hợp Dịch + Dán clipboard (PASS)
- **Ngày:** 2026-03-23
- **Tag:** [PASS] [MẸO]
- **Module:** tich-hop > buoc-02-dich-dan
- **Kết quả:** ✅ PASS
- **Bài học:**
  1. Mở rộng SonioxConfig thêm 2 field: `enable_language_identification: bool` + `translation: Option<serde_json::Value>` — dùng `skip_serializing_if` để bỏ khi None
  2. Token `translation_status`: `"original"/"none"` = text gốc, `"translation"` = text đã dịch — tách 2 stream trong recv_task
  3. One-way vi→en: nói "Xin chào" → 6 original tokens + 2 translation tokens ("Hello.") — latency rất thấp
  4. Clipboard + Ctrl+V: `arboard::Clipboard::set_text()` → 100ms delay → enigo Press Ctrl → 50ms → Click V → 50ms → Release Ctrl — cần delay đủ để OS xử lý
  5. Ưu tiên paste bản dịch nếu có, fallback transcript gốc — logic đơn giản bằng `if !translated_text.trim().is_empty()`
  6. File 442 dòng — thêm ~100 dòng so với buoc-01, chủ yếu translation token processing + paste function
- **Tham khảo:** `01-thu-nghiem/tich-hop/buoc-02-dich-dan/src/main.rs`

### #015 — buoc-03: Tích hợp Hotkey Trigger (PASS)
- **Ngày:** 2026-03-23
- **Tag:** [PASS] [MẸO]
- **Module:** tich-hop > buoc-03-hotkey
- **Kết quả:** ✅ PASS
- **Bài học:**
  1. Win32 LL hook + tokio async không tương thích trực tiếp — `GetMessageW` blocking incompatible with tokio event loop
  2. Giải pháp: chạy Win32 hook trong thread riêng, giao tiếp qua `std::sync::mpsc::channel<HotkeyEvent>` — main async loop `recv()` từ channel
  3. `HotkeyEvent` enum: `F6Down` (bắt đầu ghi), `F6Up` (dừng + paste), `Exit` (ESC thoát) — 3 sự kiện đủ dùng
  4. Mỗi lần F6Down: connect Soniox mới → start stream → ghi âm; F6Up: stop → đợi tasks → paste — session-based, không giữ WS connection lâu
  5. Pattern recv_timeout 50ms trong loop đợi F6Up — cho phép check Exit event mà không block hoàn toàn
  6. File 560 dòng — thêm ~120 dòng so với buoc-02, chủ yếu hotkey thread + main loop restructure
- **Tham khảo:** `01-thu-nghiem/tich-hop/buoc-03-hotkey/src/main.rs`

---

| Tổng mục | Pass | Fail | Mẹo | Cảnh báo | So sánh | Nghiên cứu |
|----------|------|------|------|----------|---------|------------|
| 15 | 14 | 1 | 9 | 1 | 1 | 1 |

## BÀI HỌC QUAN TRỌNG NHẤT (top 5)

> Cập nhật khi tổng mục ≥ 5.

1. cpal WASAPI: PHẢI dùng native rate + native channels từ `default_input_config()`, không hardcode
2. Channel + worker thread pattern: callback chỉ gửi data, xử lý nặng trong thread riêng — tránh lock mutex trong audio callback
3. rubato FFT resampler (chunk 1024) cho chất lượng tốt hơn naive skip-every-Nth downsample
4. `build_stream<T>` generic + `FromSample<T>` — hỗ trợ mọi sample format, không hardcode F32
5. Soniox WebSocket: connect → config JSON → binary PCM s16le 16kHz mono → empty frame → nhận tokens (is_final phân biệt confirmed vs provisional)

