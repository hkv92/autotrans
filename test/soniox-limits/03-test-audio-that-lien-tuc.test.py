# File: 03-test-audio-that-lien-tuc.test.py
# Mục tiêu: Test 10 requests liên tục với audio THẬT để xác nhận giới hạn thực tế
# Input: C:\Users\hokha\Desktop\autotrans\audio.m4a (5.8s)
# Output: _output/03-ket-qua-audio-that-lien-tuc.md
# Tiêu chí pass: Tất cả requests thành công, nhận được text thật

import os
import json
import time
import asyncio
import websockets
import subprocess
from datetime import datetime

# Config
SONIOX_API_KEY = os.getenv("SONIOX_API_KEY", "")
if not SONIOX_API_KEY:
    print("❌ Thiếu SONIOX_API_KEY")
    exit(1)

WS_URL = "wss://stt-rt.soniox.com/transcribe-websocket"
OUTPUT_DIR = "_output"
AUDIO_FILE = r"C:\Users\hokha\Desktop\autotrans\audio.m4a"

def convert_to_pcm(input_file):
    """Convert M4A to PCM s16le, 16kHz, mono"""
    output_file = "_temp_audio.pcm"
    cmd = [
        "ffmpeg", "-y", "-i", input_file,
        "-f", "s16le", "-acodec", "pcm_s16le",
        "-ar", "16000", "-ac", "1",
        output_file
    ]
    subprocess.run(cmd, capture_output=True, check=True)
    
    with open(output_file, "rb") as f:
        pcm_data = f.read()
    
    duration_s = len(pcm_data) / (16000 * 2)
    return pcm_data, duration_s

async def test_single_request(request_id, audio_data):
    """Test 1 request"""
    result = {
        "request_id": request_id,
        "status": "unknown",
        "error": None,
        "response_time_ms": 0,
        "text": "",
        "tokens_count": 0,
    }
    
    start_ms = time.time() * 1000
    
    try:
        async with websockets.connect(WS_URL) as ws:
            config = {
                "api_key": SONIOX_API_KEY,
                "model": "stt-rt-v4",
                "audio_format": "pcm_s16le",
                "sample_rate": 16000,
                "num_channels": 1,
            }
            await ws.send(json.dumps(config))
            
            # Gửi audio chunks
            chunk_size = 65536
            offset = 0
            while offset < len(audio_data):
                end = min(offset + chunk_size, len(audio_data))
                await ws.send(audio_data[offset:end])
                offset = end
            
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
                        for token in data["tokens"]:
                            if token.get("is_final"):
                                tokens.append(token)
                    
                    if data.get("finished"):
                        result["status"] = "success"
                        break
                        
                except asyncio.TimeoutError:
                    result["status"] = "timeout"
                    result["error"] = "Timeout 30s"
                    break
            
            result["tokens_count"] = len(tokens)
            result["text"] = "".join([t.get("text", "") for t in tokens])
            
    except Exception as e:
        result["status"] = "exception"
        result["error"] = str(e)
    
    result["response_time_ms"] = int(time.time() * 1000 - start_ms)
    return result

async def test_consecutive(num_requests, audio_data):
    """Test nhiều requests liên tục"""
    results = []
    for i in range(num_requests):
        print(f"  [{i+1}/{num_requests}] Đang gửi request...")
        result = await test_single_request(i+1, audio_data)
        results.append(result)
        
        status_icon = "✅" if result["status"] == "success" else "❌"
        print(f"  {status_icon} Request {i+1}: {result['status']} ({result['response_time_ms']}ms, {result['tokens_count']} tokens)")
        
        if result["text"]:
            print(f"     Text: {result['text'][:50]}...")
    
    return results

def write_results(results, audio_duration_s):
    """Ghi kết quả"""
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    output_file = f"{OUTPUT_DIR}/03-ket-qua-audio-that-lien-tuc.md"
    
    with open(output_file, "w", encoding="utf-8") as f:
        f.write(f"# Kết quả test: 10 requests liên tục với audio thật\n\n")
        f.write(f"**Thời gian:** {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n\n")
        f.write(f"**Audio:** {AUDIO_FILE} ({audio_duration_s:.1f}s)\n\n")
        
        success_count = sum(1 for r in results if r["status"] == "success")
        
        f.write("## Tổng quan\n\n")
        f.write(f"- Tổng số request: {len(results)}\n")
        f.write(f"- Thành công: {success_count}\n")
        f.write(f"- Lỗi: {len(results) - success_count}\n\n")
        
        f.write("## Chi tiết\n\n")
        f.write("| ID | Status | Time (ms) | Tokens | Text (50 ký tự đầu) |\n")
        f.write("|----|--------|-----------|--------|---------------------|\n")
        
        for r in results:
            text_preview = r["text"][:50] if r["text"] else ""
            f.write(f"| {r['request_id']} | {r['status']} | {r['response_time_ms']} | {r['tokens_count']} | {text_preview} |\n")
        
        f.write("\n## Phân tích\n\n")
        if success_count > 0:
            avg_time = sum(r["response_time_ms"] for r in results if r["status"] == "success") / success_count
            avg_tokens = sum(r["tokens_count"] for r in results if r["status"] == "success") / success_count
            f.write(f"- Thời gian trung bình: {avg_time:.0f}ms\n")
            f.write(f"- Tokens trung bình: {avg_tokens:.1f}\n")
        
        f.write("\n---\n*Test script: 03-test-audio-that-lien-tuc.test.py*\n")
    
    print(f"\n📄 Đã ghi kết quả: {output_file}")
    return output_file

async def main():
    print("=" * 60)
    print("TEST: 10 requests liên tục với audio thật")
    print("=" * 60)
    
    print(f"\n🔄 Đang convert audio...")
    pcm_data, duration_s = convert_to_pcm(AUDIO_FILE)
    print(f"✅ Audio: {len(pcm_data)} bytes ({duration_s:.1f}s)")
    
    print(f"\n🔄 Bắt đầu test 10 requests...")
    results = await test_consecutive(10, pcm_data)
    
    write_results(results, duration_s)
    print(f"\n✅ Test hoàn tất.")

if __name__ == "__main__":
    asyncio.run(main())

