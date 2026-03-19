# File: 02-test-audio-that.test.py
# Mục tiêu: Test Soniox với audio THẬT có tiếng nói để xác nhận transcription hoạt động
# Input: C:\Users\hokha\Desktop\autotrans\audio.m4a
# Output: _output/02-ket-qua-audio-that.md
# Tiêu chí pass: Nhận được text transcription thật sự (tokens > 0)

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
    print("❌ Thiếu SONIOX_API_KEY. Set biến môi trường trước khi chạy:")
    print('   $env:SONIOX_API_KEY="your_key_here"')
    exit(1)

WS_URL = "wss://stt-rt.soniox.com/transcribe-websocket"
OUTPUT_DIR = "_output"
AUDIO_FILE = r"C:\Users\hokha\Desktop\autotrans\audio.m4a"

def convert_to_pcm(input_file):
    """Convert M4A to PCM s16le, 16kHz, mono using ffmpeg"""
    print(f"🔄 Đang convert {input_file} sang PCM...")
    
    # Check if ffmpeg exists
    try:
        subprocess.run(["ffmpeg", "-version"], capture_output=True, check=True)
    except:
        print("❌ Không tìm thấy ffmpeg. Cài đặt ffmpeg trước:")
        print("   winget install ffmpeg")
        exit(1)
    
    # Convert to PCM
    output_file = "_temp_audio.pcm"
    cmd = [
        "ffmpeg", "-y", "-i", input_file,
        "-f", "s16le",
        "-acodec", "pcm_s16le",
        "-ar", "16000",
        "-ac", "1",
        output_file
    ]
    
    result = subprocess.run(cmd, capture_output=True, text=True)
    if result.returncode != 0:
        print(f"❌ Lỗi convert: {result.stderr}")
        exit(1)
    
    # Read PCM data
    with open(output_file, "rb") as f:
        pcm_data = f.read()
    
    # Calculate duration
    sample_rate = 16000
    bytes_per_sample = 2  # s16le = 2 bytes
    duration_s = len(pcm_data) / (sample_rate * bytes_per_sample)
    
    print(f"✅ Convert xong: {len(pcm_data)} bytes ({duration_s:.1f}s)")
    
    return pcm_data, duration_s

async def test_with_real_audio(audio_data, duration_s):
    """Test với audio thật"""
    result = {
        "start_time": datetime.now().isoformat(),
        "status": "unknown",
        "error": None,
        "response_time_ms": 0,
        "text": "",
        "tokens_count": 0,
        "audio_duration_s": duration_s,
    }
    
    start_ms = time.time() * 1000
    
    try:
        async with websockets.connect(WS_URL) as ws:
            # Gửi config
            config = {
                "api_key": SONIOX_API_KEY,
                "model": "stt-rt-v4",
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
                        for token in data["tokens"]:
                            if token.get("is_final"):
                                tokens.append(token)
                    
                    if data.get("finished"):
                        result["status"] = "success"
                        break
                        
                except asyncio.TimeoutError:
                    result["status"] = "timeout"
                    result["error"] = "Timeout 30s waiting for response"
                    break
            
            result["tokens_count"] = len(tokens)
            result["text"] = "".join([t.get("text", "") for t in tokens])
            
    except Exception as e:
        result["status"] = "exception"
        result["error"] = str(e)
    
    end_ms = time.time() * 1000
    result["response_time_ms"] = int(end_ms - start_ms)
    result["end_time"] = datetime.now().isoformat()
    
    return result

def write_result(result):
    """Ghi kết quả ra file markdown"""
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    
    output_file = f"{OUTPUT_DIR}/02-ket-qua-audio-that.md"
    
    with open(output_file, "w", encoding="utf-8") as f:
        f.write(f"# Kết quả test: Audio thật\n\n")
        f.write(f"**Thời gian:** {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n\n")
        f.write(f"**File audio:** `{AUDIO_FILE}`\n\n")
        
        f.write("## Kết quả\n\n")
        f.write(f"- Status: **{result['status']}**\n")
        f.write(f"- Thời lượng audio: {result['audio_duration_s']:.1f}s\n")
        f.write(f"- Thời gian xử lý: {result['response_time_ms']}ms\n")
        f.write(f"- Số tokens: {result['tokens_count']}\n\n")
        
        if result['error']:
            f.write(f"## Lỗi\n\n```\n{result['error']}\n```\n\n")
        
        if result['text']:
            f.write(f"## Text nhận được\n\n```\n{result['text']}\n```\n\n")
        else:
            f.write(f"## Text nhận được\n\n*(Không có text)*\n\n")
        
        f.write("\n---\n")
        f.write("*Test script: 02-test-audio-that.test.py*\n")
    
    print(f"\n📄 Đã ghi kết quả: {output_file}")
    return output_file

async def main():
    print("=" * 60)
    print("TEST SONIOX: Audio thật có tiếng nói")
    print("=" * 60)
    
    # Convert audio
    pcm_data, duration_s = convert_to_pcm(AUDIO_FILE)
    
    # Test
    print(f"\n🔄 Đang gửi audio đến Soniox...")
    result = await test_with_real_audio(pcm_data, duration_s)
    
    # Report
    status_icon = "✅" if result["status"] == "success" else "❌"
    print(f"\n{status_icon} Status: {result['status']}")
    print(f"   Tokens: {result['tokens_count']}")
    print(f"   Time: {result['response_time_ms']}ms")
    
    if result['text']:
        print(f"\n📝 Text: {result['text'][:100]}...")
    
    # Write result
    output_file = write_result(result)
    
    print(f"\n✅ Test hoàn tất.")

if __name__ == "__main__":
    asyncio.run(main())

