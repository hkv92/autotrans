# CÂY TÍNH NĂNG: VOICE-TO-TEXT

> Phân rã tính năng Voice-to-Text → module → sub-module. Cập nhật trạng thái liên tục.

---

## KÝ HIỆU

- ⬜ Chưa test | 🔄 Đang test | ✅ Pass | ❌ Fail | ⏸️ Tạm bỏ

---

## TÍNH NĂNG: VOICE-TO-TEXT

> Mô tả: Bấm phím tắt → Ghi âm giọng nói → Chuyển thành text qua Soniox API → Dán vào vị trí con trỏ

### mod-01: Audio Recording (Ghi âm)
| # | Sub-module | Mô tả | Phụ thuộc | Thứ tự | Trạng thái |
|---|-----------|-------|-----------|--------|------------|
| 01 | list-devices | Liệt kê audio input devices | không | 1 | ⬜ |
| 02 | record-wav | Ghi âm từ mic → lưu WAV file | sub-01 | 2 | ⬜ |
| 03 | start-stop | Start/stop recording on demand | sub-02 | 3 | ⬜ |

**Tích hợp module:** ⬜

### mod-02: Soniox Integration (Chuyển giọng nói thành text)
| # | Sub-module | Mô tả | Phụ thuộc | Thứ tự | Trạng thái |
|---|-----------|-------|-----------|--------|------------|
| 01 | websocket-connect | Kết nối WebSocket tới Soniox | không | 4 | ⬜ |
| 02 | stream-audio | Stream audio data realtime | sub-01 | 5 | ⬜ |
| 03 | receive-transcript | Nhận kết quả transcription | sub-02 | 6 | ⬜ |

**Tích hợp module:** ⬜

### mod-03: Workflow Integration (Tích hợp vào app)
| # | Sub-module | Mô tả | Phụ thuộc | Thứ tự | Trạng thái |
|---|-----------|-------|-----------|--------|------------|
| 01 | hotkey-trigger | Đăng ký phím tắt voice | không | 7 | ⬜ |
| 02 | recording-indicator | Hiện UI "Đang ghi âm..." | sub-01 | 8 | ⬜ |
| 03 | paste-text | Dán text vào vị trí con trỏ | sub-02 | 9 | ⬜ |

**Tích hợp module:** ⬜

### Tích hợp tính năng Voice-to-Text: ⬜

---

## THỐNG KÊ

| Module | Tổng sub | Pass | Fail | Chưa test |
|--------|----------|------|------|-----------|
| mod-01: Audio Recording | 3 | 0 | 0 | 3 |
| mod-02: Soniox Integration | 3 | 0 | 0 | 3 |
| mod-03: Workflow Integration | 3 | 0 | 0 | 3 |
| **Tổng** | **9** | **0** | **0** | **9** |

