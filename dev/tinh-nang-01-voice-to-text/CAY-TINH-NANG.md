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
| 01 | list-devices | Liệt kê audio input devices | không | 1 | ✅ |
| 02 | record-wav | Ghi âm từ mic → lưu WAV file | sub-01 | 2 | ✅ |
| 03 | start-stop | Start/stop recording on demand | sub-02 | 3 | ✅ |

**Tích hợp module:** ⬜

### mod-02: Soniox Integration (Chuyển giọng nói thành text)
| # | Sub-module | Mô tả | Phụ thuộc | Thứ tự | Trạng thái |
|---|-----------|-------|-----------|--------|------------|
| 01 | websocket-connect | Kết nối WebSocket tới Soniox | không | 4 | ✅ |
| 02 | stream-audio | Stream audio data realtime | sub-01 | 5 | ✅ |
| 03 | receive-transcript | Nhận kết quả transcription | sub-02 | 6 | ✅ |

**Tích hợp module:** ⬜

### mod-03: Workflow Integration (Tích hợp vào app)
| # | Sub-module | Mô tả | Phụ thuộc | Thứ tự | Trạng thái |
|---|-----------|-------|-----------|--------|------------|
| 01 | hotkey-trigger | Đăng ký phím tắt voice (press-and-hold) | không | 7 | ✅ |
| 02 | recording-indicator | Overlay window với waveform + trạng thái | sub-01 | 8 | ✅ |
| 03 | paste-text | Dán text vào vị trí con trỏ | không | 9 | ✅ |

**Tích hợp module:** ⬜

### mod-04: Translation (Dịch tùy chọn — Soniox built-in)
| # | Sub-module | Mô tả | Phụ thuộc | Thứ tự | Trạng thái |
|---|-----------|-------|-----------|--------|------------|
| 01 | soniox-one-way-translation | Dịch một chiều qua Soniox (vi → en) | mod-02 | 10 | ✅ |
| 02 | soniox-two-way-translation | Dịch hai chiều qua Soniox (vi ↔ en) | mod-02 | 11 | ✅ |

**Tích hợp module:** ⬜

### mod-05: Settings UI (Tab Voice-to-Text)
| # | Sub-module | Mô tả | Phụ thuộc | Thứ tự | Trạng thái |
|---|-----------|-------|-----------|--------|------------|
| 01 | voice-config-struct | Mở rộng Settings struct với voice config | không | 12 | ✅ |
| 02 | settings-tab-ui | Tab mới "Voice-to-Text" trong Settings window | sub-01 | 13 | ✅ |
| 03 | mic-list-dropdown | Dropdown danh sách mic (gọi backend list devices) | mod-01/sub-01 | 14 | ✅ |

**Tích hợp module:** ✅

### mod-06: Pipeline & Error Handling (Vận hành)
| # | Sub-module | Mô tả | Phụ thuộc | Thứ tự | Trạng thái |
|---|-----------|-------|-----------|--------|------------|
| 01 | pipeline-orchestration | Điều phối: record → soniox → (translate) → paste | mod-01,02,03,04 | 15 | ✅ |
| 02 | error-toast | Hiện toast notification khi lỗi (dùng sonner) | không | 16 | ✅ |
| 03 | overlay-cleanup | Ẩn overlay + reset trạng thái khi xong/lỗi | mod-03/sub-02 | 17 | ✅ |

**Tích hợp module:** ✅

### Tích hợp (Phase 3 — Ghép nối)
| # | Bước | Mô tả | Modules | Trạng thái |
|---|------|-------|---------|------------|
| 01 | buoc-01-audio-soniox | Mic → Soniox → Transcript realtime | mod-01 + mod-02 | ✅ |
| 02 | buoc-02-dich-dan | + Translation → Clipboard → Ctrl+V | + mod-04 + mod-03/paste | ✅ |
| 03 | buoc-03-hotkey | + F6 press-and-hold trigger | + mod-03/hotkey | ✅ |

### Tích hợp tính năng Voice-to-Text: ✅ Phase 3 hoàn thành

---

## KHÍA CẠNH TỪNG MODULE CON

> Phân tích theo BƯỚC 1.3: tài nguyên chung, tiến trình, khía cạnh riêng

```
Tính năng: Voice-to-Text
  Khía cạnh tổng: ✅ Realtime UI, ✅ Công việc nền, ✅ API ngoài, ✅ Xử lý lỗi

  mod-01: Audio Recording
    Tài nguyên chung: audio stream (tạo, mod-02 đọc)
    Tiến trình: không cần (ghi liên tục cho đến khi thả phím)
    Khía cạnh riêng: lỗi mic không tìm thấy, mic bị chiếm bởi app khác

  mod-02: Soniox Integration
    Tài nguyên chung: audio buffer (đọc từ mod-01), text result (tạo)
    Tiến trình: không cần hiện % (chờ API trả về)
    Khía cạnh riêng: timeout mạng, API key sai, quota hết, text rỗng

  mod-03: Workflow Integration
    Tài nguyên chung: overlay window state, clipboard
    Tiến trình: overlay hiện trạng thái (recording → processing → translating)
    Khía cạnh riêng: hotkey conflict với app khác, overlay position

  mod-04: Translation
    Tài nguyên chung: Soniox WebSocket (dùng chung với mod-02, thêm translation config)
    Tiến trình: overlay đổi sang "Đang dịch..." (nếu có)
    Khía cạnh riêng: Soniox translation built-in, không cần API riêng

  mod-05: Settings UI
    Tài nguyên chung: settings store (đọc/ghi)
    Tiến trình: không cần
    Khía cạnh riêng: validate API key format, refresh mic list

  mod-06: Pipeline & Error
    Tài nguyên chung: tất cả module trên
    Tiến trình: điều phối trạng thái overlay theo từng bước
    Khía cạnh riêng: cleanup khi lỗi ở bất kỳ bước nào, đảm bảo overlay luôn ẩn
```

---

## THỐNG KÊ

| Module | Tổng sub | Pass | Fail | Chưa test |
|--------|----------|------|------|-----------|
| mod-01: Audio Recording | 3 | 3 | 0 | 0 |
| mod-02: Soniox Integration | 3 | 3 | 0 | 0 |
| mod-03: Workflow Integration | 3 | 3 | 0 | 0 |
| mod-04: Translation | 2 | 2 | 0 | 0 |
| mod-05: Settings UI | 3 | 3 | 0 | 0 |
| mod-06: Pipeline & Error | 3 | 3 | 0 | 0 |
| **Tổng** | **17** | **17** | **0** | **0** |

