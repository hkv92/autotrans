# File: 01-test-audio-ngan-lien-tuc.test.py
# Mục tiêu: Test Soniox với audio ngắn 3-5s liên tục, không dịch
# Input: File audio mẫu 3-5s (hoặc tạo audio giả)
# Output: _output/01-ket-qua.md (bảng kết quả chi tiết)
# Tiêu chí pass: Tìm được giới hạn thực tế (timeout, rate limit, concurrent)

import os
import json
import time
import asyncio
import websockets
from datetime import datetime

# Config
SONIOX_API_KEY = os.getenv("SONIOX_API_KEY", "")
if not SONIOX_API_KEY:
    print("❌ Thiếu SONIOX_API_KEY. Set biến môi trường trước khi chạy:")
    print('   $env:SONIOX_API_KEY="your_key_here"')
    exit(1)

WS_URL = "wss://stt-rt.soniox.com/transcribe-websocket"
OUTPUT_DIR = "_output"

# Tạo audio giả (PCM s16le, 16kHz, mono, 3 giây = 96000 bytes)
def create_fake_audio_3s():
    """Tạo audio giả 3s: PCM s16le, 16kHz, mono"""
    sample_rate = 16000
    duration_s = 3
    num_samples = sample_rate * duration_s
    # Tạo sine wave đơn giản (giả lập tiếng nói)
    import struct
    audio_bytes = bytearray()
    for i in range(num_samples):
        # Sine wave 440Hz (note A4)
        value = int(16000 * (i % 100) / 100)  # Simple sawtooth wave
        audio_bytes.extend(struct.pack('<h', value))
    return bytes(audio_bytes)

# Test 1 request
async def test_single_request(request_id, audio_data):
    """Gửi 1 request đến Soniox, đo thời gian"""
    result = {
        "request_id": request_id,
        "start_time": datetime.now().isoformat(),
        "status": "unknown",
        "error": None,
        "response_time_ms": 0,
        "text": "",
        "tokens_count": 0,
    }
    
    start_ms = time.time() * 1000
    
    try:
        async with websockets.connect(WS_URL) as ws:
            # Gửi config - CHỈ CÁC THAM SỐ TỐI THIỂU theo tài liệu chính thức
            # Không dùng endpoint detection để test giới hạn cơ bản nhất
            config = {
                "api_key": SONIOX_API_KEY,
                "model": "stt-rt-v4",  # Model chính thức theo docs
                "audio_format": "pcm_s16le",
                "sample_rate": 16000,
                "num_channels": 1,
            }
            await ws.send(json.dumps(config))
            
            # Gửi audio (chia chunk 64KB)
            chunk_size = 65536
            offset = 0
            while offset < len(audio_data):
                end = min(offset + chunk_size, len(audio_data))
                await ws.send(audio_data[offset:end])
                offset = end
            
            # Gửi end-of-audio signal
            await ws.send("")
            
            # Nhận response
            tokens = []
            while True:
                try:
                    msg = await asyncio.wait_for(ws.recv(), timeout=30)
                    data = json.loads(msg)
                    
                    if "error_code" in data:
                        result["status"] = "error"
                        result["error"] = f"{data['error_code']}: {data.get('error_message', '')}"
                        break
                    
                    if "tokens" in data:
                        tokens.extend(data["tokens"])
                    
                    if data.get("finished"):
                        result["status"] = "success"
                        break
                        
                except asyncio.TimeoutError:
                    result["status"] = "timeout"
                    result["error"] = "Timeout 30s waiting for response"
                    break
            
            result["tokens_count"] = len(tokens)
            result["text"] = " ".join([t.get("text", "") for t in tokens])
            
    except Exception as e:
        result["status"] = "exception"
        result["error"] = str(e)
    
    end_ms = time.time() * 1000
    result["response_time_ms"] = int(end_ms - start_ms)
    result["end_time"] = datetime.now().isoformat()
    
    return result

# Test liên tục
async def test_consecutive_requests(num_requests=10, delay_between_ms=0):
    """Test gửi nhiều request liên tục"""
    print(f"🔄 Bắt đầu test {num_requests} requests liên tục (delay={delay_between_ms}ms)...")
    
    audio_data = create_fake_audio_3s()
    print(f"✅ Đã tạo audio giả: {len(audio_data)} bytes (3s)")
    
    results = []
    for i in range(num_requests):
        print(f"  [{i+1}/{num_requests}] Đang gửi request...")
        result = await test_single_request(i+1, audio_data)
        results.append(result)
        
        status_icon = "✅" if result["status"] == "success" else "❌"
        print(f"  {status_icon} Request {i+1}: {result['status']} ({result['response_time_ms']}ms)")
        
        if result["status"] == "error":
            print(f"     Lỗi: {result['error']}")
        
        if delay_between_ms > 0 and i < num_requests - 1:
            await asyncio.sleep(delay_between_ms / 1000)
    
    return results

# Ghi kết quả
def write_results(results, test_name):
    """Ghi kết quả ra file markdown"""
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    
    output_file = f"{OUTPUT_DIR}/01-ket-qua-{test_name}.md"
    
    with open(output_file, "w", encoding="utf-8") as f:
        f.write(f"# Kết quả test: {test_name}\n\n")
        f.write(f"**Thời gian:** {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n\n")
        
        # Tổng quan
        success_count = sum(1 for r in results if r["status"] == "success")
        error_count = sum(1 for r in results if r["status"] == "error")
        timeout_count = sum(1 for r in results if r["status"] == "timeout")
        
        f.write("## Tổng quan\n\n")
        f.write(f"- Tổng số request: {len(results)}\n")
        f.write(f"- Thành công: {success_count}\n")
        f.write(f"- Lỗi: {error_count}\n")
        f.write(f"- Timeout: {timeout_count}\n\n")
        
        # Bảng chi tiết
        f.write("## Chi tiết từng request\n\n")
        f.write("| ID | Status | Time (ms) | Tokens | Error |\n")
        f.write("|----|--------|-----------|--------|-------|\n")
        
        for r in results:
            error_short = (r["error"][:50] + "...") if r["error"] and len(r["error"]) > 50 else (r["error"] or "")
            f.write(f"| {r['request_id']} | {r['status']} | {r['response_time_ms']} | {r['tokens_count']} | {error_short} |\n")
        
        # Phân tích
        f.write("\n## Phân tích\n\n")
        
        if success_count > 0:
            avg_time = sum(r["response_time_ms"] for r in results if r["status"] == "success") / success_count
            f.write(f"- Thời gian trung bình (success): {avg_time:.0f}ms\n")
        
        # Tìm lỗi đầu tiên
        first_error = next((r for r in results if r["status"] != "success"), None)
        if first_error:
            f.write(f"- Lỗi đầu tiên: Request #{first_error['request_id']} - {first_error['error']}\n")
        
        f.write("\n---\n")
        f.write("*Test script: 01-test-audio-ngan-lien-tuc.test.py*\n")
    
    print(f"\n📄 Đã ghi kết quả: {output_file}")
    return output_file

# Main
async def main():
    print("=" * 60)
    print("TEST SONIOX: Audio ngắn 3-5s liên tục (không dịch)")
    print("=" * 60)
    
    # Test 1: 10 requests liên tục, không delay
    results = await test_consecutive_requests(num_requests=10, delay_between_ms=0)
    output_file = write_results(results, "10-requests-no-delay")
    
    print(f"\n✅ Test hoàn tất. Mở file kết quả...")
    os.system(f'Start-Process "{os.path.abspath(output_file)}"')

if __name__ == "__main__":
    asyncio.run(main())

