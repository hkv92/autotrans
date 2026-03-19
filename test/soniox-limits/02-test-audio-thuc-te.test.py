# File: 02-test-audio-thuc-te.test.py
# Mục tiêu: Test Soniox với audio THẬT có tiếng nói để xác nhận transcription hoạt động
# Input: File audio M4A thật
# Output: _output/02-ket-qua-audio-thuc-te.md
# Tiêu chí pass: Nhận được text transcription từ Soniox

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

# Convert M4A sang PCM s16le 16kHz mono bằng ffmpeg
def convert_audio_to_pcm(input_file):
    """Convert audio file sang PCM s16le, 16kHz, mono"""
    print(f"🔄 Đang convert audio: {input_file}")
    
    # Tạo temp file
    temp_pcm = "_temp_audio.pcm"
    
    # Dùng ffmpeg convert
    cmd = [
        "ffmpeg",
        "-i", input_file,
        "-f", "s16le",
        "-acodec", "pcm_s16le",
        "-ar", "16000",
        "-ac", "1",
        "-y",
        temp_pcm
    ]
    
    try:
        result = subprocess.run(cmd, capture_output=True, text=True)
        if result.returncode != 0:
            print(f"❌ Lỗi ffmpeg: {result.stderr}")
            return None
        
        # Đọc PCM data
        with open(temp_pcm, "rb") as f:
            pcm_data = f.read()
        
        # Xóa temp file
        os.remove(temp_pcm)
        
        duration_s = len(pcm_data) / (16000 * 2)  # 16kHz, 2 bytes per sample
        print(f"✅ Convert xong: {len(pcm_data)} bytes (~{duration_s:.1f}s)")
        
        return pcm_data
        
    except FileNotFoundError:
        print("❌ Không tìm thấy ffmpeg. Cài đặt: https://ffmpeg.org/download.html")
        return None
    except Exception as e:
        print(f"❌ Lỗi convert: {e}")
        return None

# Test với audio thật
async def test_real_audio(audio_data):
    """Gửi audio thật đến Soniox"""
    result = {
        "start_time": datetime.now().isoformat(),
        "status": "unknown",
        "error": None,
        "response_time_ms": 0,
        "text_original": "",
        "text_translation": "",
        "tokens_count": 0,
        "audio_size_bytes": len(audio_data),
    }
    
    start_ms = time.time() * 1000
    
    try:
        async with websockets.connect(WS_URL) as ws:
            # Gửi config - CHỈ THAM SỐ TỐI THIỂU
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
            chunks_sent = 0
            while offset < len(audio_data):
                end = min(offset + chunk_size, len(audio_data))
                await ws.send(audio_data[offset:end])
                chunks_sent += 1
                offset = end
            
            print(f"  📤 Đã gửi {chunks_sent} chunks ({len(audio_data)} bytes)")
            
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
            
            # Tách text original và translation
            for token in tokens:
                if token.get("text"):
                    result["text_original"] += token["text"]
            
    except Exception as e:
        result["status"] = "exception"
        result["error"] = str(e)
    
    end_ms = time.time() * 1000
    result["response_time_ms"] = int(end_ms - start_ms)
    result["end_time"] = datetime.now().isoformat()
    
    return result

# Main
async def main():
    print("=" * 60)
    print("TEST SONIOX: Audio thực tế có tiếng nói")
    print("=" * 60)
    
    # Convert audio
    audio_file = r"C:\Users\hokha\Desktop\autotrans\Bản ghi mới 3.m4a"
    pcm_data = convert_audio_to_pcm(audio_file)
    
    if not pcm_data:
        print("❌ Không thể convert audio. Test dừng.")
        return
    
    # Test
    print("\n🔄 Đang gửi request đến Soniox...")
    result = await test_real_audio(pcm_data)
    
    # Hiển thị kết quả
    print(f"\n{'='*60}")
    print(f"Status: {result['status']}")
    print(f"Time: {result['response_time_ms']}ms")
    print(f"Tokens: {result['tokens_count']}")
    
    if result['status'] == 'success':
        print(f"\n📝 Text nhận được:")
        print(f"{result['text_original']}")
    else:
        print(f"\n❌ Lỗi: {result['error']}")
    
    # Ghi file
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    output_file = f"{OUTPUT_DIR}/02-ket-qua-audio-thuc-te.md"
    
    with open(output_file, "w", encoding="utf-8") as f:
        f.write(f"# Kết quả test: Audio thực tế\n\n")
        f.write(f"**Thời gian:** {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n\n")
        f.write(f"## Thông tin\n\n")
        f.write(f"- File audio: `{audio_file}`\n")
        f.write(f"- Kích thước PCM: {result['audio_size_bytes']} bytes\n")
        f.write(f"- Thời lượng: ~{result['audio_size_bytes']/(16000*2):.1f}s\n\n")
        f.write(f"## Kết quả\n\n")
        f.write(f"- Status: **{result['status']}**\n")
        f.write(f"- Response time: {result['response_time_ms']}ms\n")
        f.write(f"- Tokens: {result['tokens_count']}\n\n")
        
        if result['status'] == 'success':
            f.write(f"## Text transcription\n\n")
            f.write(f"```\n{result['text_original']}\n```\n")
        else:
            f.write(f"## Lỗi\n\n")
            f.write(f"```\n{result['error']}\n```\n")
    
    print(f"\n📄 Đã ghi kết quả: {output_file}")

if __name__ == "__main__":
    asyncio.run(main())

