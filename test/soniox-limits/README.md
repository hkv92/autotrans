# Test giới hạn Soniox API

Thư mục này chứa các test script để tìm giới hạn thực tế của Soniox WebSocket API.

## Mục tiêu

Tìm hiểu giới hạn thực tế:
- Timeout khi gửi audio
- Rate limit (số request/phút)
- Concurrent requests (số request đồng thời)
- Thời lượng audio tối đa
- Ảnh hưởng của translation đến tốc độ

## Cách chạy

### Yêu cầu
- Python 3.x
- `pip install websockets`
- Biến môi trường `SONIOX_API_KEY`

### Chạy test
```powershell
# Set API key
$env:SONIOX_API_KEY="your_key_here"

# Chạy test
cd c:\Users\hokha\Desktop\autotrans\test\soniox-limits
python 01-test-audio-ngan-lien-tuc.test.py
```

## Kết quả

Kết quả test được ghi vào thư mục `_output/` dạng markdown.

## Test đã chạy

### ✅ Test 01: Audio ngắn 3s liên tục (10 requests, không delay)

**Ngày:** 2026-03-19 21:16

**Kết quả:** PASS - 10/10 requests thành công

**Phát hiện:**
- Config tối thiểu hoạt động tốt: chỉ cần `api_key`, `model`, `audio_format`, `sample_rate`, `num_channels`
- Không cần `enable_endpoint_detection` hay `max_endpoint_delay_ms` cho test cơ bản
- Thời gian phản hồi trung bình: ~3.7 giây cho audio 3 giây
- Không có lỗi 408 (timeout) hay 429 (rate limit) khi gửi 10 requests liên tục
- API xử lý ổn định, không có biến động lớn về thời gian phản hồi (3.6-3.8s)

**Kết luận:**
- Soniox API cho phép gửi ít nhất 10 requests liên tục mà không bị rate limit
- Config trong app (SonioxClient.ts) có thêm `enable_endpoint_detection` và `max_endpoint_delay_ms` là hợp lệ theo tài liệu chính thức
- Lỗi 400 trước đó do dùng model sai (`stt-rt-preview` thay vì `stt-rt-v4`)

**File tham khảo:** `_tham-khao/01-test-audio-ngan-lien-tuc.pass.py`

