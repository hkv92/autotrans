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

---

## THỐNG KÊ

| Tổng mục | Pass | Fail | Mẹo | Cảnh báo | So sánh | Nghiên cứu |
|----------|------|------|------|----------|---------|------------|
| 1 | 1 | 0 | 0 | 0 | 0 | 0 |

## BÀI HỌC QUAN TRỌNG NHẤT (top 5)

> Cập nhật khi tổng mục ≥ 5.

1. (cập nhật khi có đủ kinh nghiệm)
2.
3.
4.
5.

