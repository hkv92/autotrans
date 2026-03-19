# Kết quả: 01 - Test audio ngắn 3s liên tục

| Mục | Giá trị |
|-----|---------|
| Ngày | 2026-03-19 21:16 |
| Trạng thái | ✅ PASS |
| Thời gian chạy | ~40 giây (10 requests) |
| File output | `_output/01-ket-qua-10-requests-no-delay.md` |

## Mục tiêu test

Test khả năng xử lý 10 requests liên tục với audio ngắn 3 giây, không có delay giữa các requests, để tìm giới hạn thực tế của Soniox API về:
- Rate limit (số request liên tục)
- Timeout
- Thời gian phản hồi

## Kết quả

**10/10 requests thành công** - không có lỗi 408 (timeout) hay 429 (rate limit)

### Thời gian phản hồi

| Request | Thời gian (ms) |
|---------|----------------|
| 1 | 3818 |
| 2 | 3700 |
| 3 | 3694 |
| 4 | 3654 |
| 5 | 3615 |
| 6 | 3644 |
| 7 | 3705 |
| 8 | 3645 |
| 9 | 3731 |
| 10 | 3621 |
| **Trung bình** | **3683ms** |

## Kinh nghiệm rút ra

### Config tối thiểu hoạt động tốt

Chỉ cần 5 tham số bắt buộc:
```json
{
  "api_key": "...",
  "model": "stt-rt-v4",
  "audio_format": "pcm_s16le",
  "sample_rate": 16000,
  "num_channels": 1
}
```

### Các tham số tùy chọn

- `enable_endpoint_detection`: Hợp lệ, dùng để phát hiện khi người nói dừng
- `max_endpoint_delay_ms`: Chỉ dùng KHI đã bật `enable_endpoint_detection`, giá trị 500-3000ms
- `language_hints`: Nên có khi dùng translation, ví dụ `["en", "es"]`

### Giới hạn phát hiện được

- **Rate limit:** Ít nhất 10 requests liên tục không bị chặn
- **Thời gian phản hồi:** Ổn định ~3.7s cho audio 3s (overhead ~0.7s)
- **Không có timeout:** Tất cả requests hoàn thành trong 10s

## Vấn đề gặp phải

### Lần 1: FAIL - Lỗi 400 "Model does not support max_endpoint_delay_ms"

**Nguyên nhân:** Dùng model sai `stt-rt-preview` thay vì `stt-rt-v4`

**Giải pháp:** Đổi sang model chính thức `stt-rt-v4` theo tài liệu

### Lần 2: PASS

Sau khi sửa model → tất cả 10 requests thành công

## Kết luận

1. **Config trong app (SonioxClient.ts) là ĐÚNG:**
   - Model `stt-rt-v4` ✅
   - Có `enable_endpoint_detection` và `max_endpoint_delay_ms` ✅
   - Cần thêm `language_hints` khi dùng translation ✅

2. **Soniox API ổn định:**
   - Cho phép ít nhất 10 requests liên tục
   - Thời gian phản hồi đều đặn
   - Không có lỗi timeout hay rate limit

3. **Lỗi H3 (translation) trước đó:**
   - Không phải do giới hạn API
   - Có thể do thiếu `language_hints` (đã fix trong session trước)
   - Cần test lại H3 với config đã sửa

## Bước tiếp theo

1. Quay lại test H3 (có translation) với config đã fix `language_hints`
2. Tiếp tục các test H4-H5, E1-E5, X1-X5
3. Ghi kết quả kiểm thử tổng hợp

