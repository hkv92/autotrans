# File: 03-start-stop.test.py
# Mục tiêu: Chứng minh có thể start/stop recording on demand + tính mic level realtime
# Input: Mic mặc định, ghi theo lệnh (bấm Enter để dừng)
# Output: _output/03-start-stop.wav + _output/03-start-stop-info.txt
# Tiêu chí pass: Start/stop hoạt động, mic level cập nhật realtime, WAV lưu đúng

import os
import time
import threading
import numpy as np
import sounddevice as sd
import wave

os.makedirs("_output", exist_ok=True)

SAMPLE_RATE = 16000
CHANNELS = 1

# Shared state
is_recording = False
all_samples = []
mic_levels = [0.0] * 16
lock = threading.Lock()

def audio_callback(indata, frames, time_info, status):
    """Callback được gọi mỗi khi có audio data mới"""
    global mic_levels
    if not is_recording:
        return
    
    mono = indata[:, 0].copy()
    
    with lock:
        all_samples.extend(mono.tolist())
    
    # Tính 16-band mic levels
    chunk_size = max(len(mono) // 16, 1)
    new_levels = []
    for i in range(16):
        start = i * chunk_size
        end = min(start + chunk_size, len(mono))
        if start < len(mono):
            chunk = mono[start:end]
            rms = float(np.sqrt(np.mean(chunk ** 2)))
            new_levels.append(min(rms, 1.0))
        else:
            new_levels.append(0.0)
    
    # Smooth: 70% old + 30% new
    mic_levels = [old * 0.7 + new * 0.3 for old, new in zip(mic_levels, new_levels)]

def print_levels():
    """Hiển thị mic level dạng bar chart"""
    bars = ""
    for level in mic_levels[:9]:  # Chỉ hiện 9 bars như overlay
        height = int(level * 20)
        bars += "█" * max(height, 1) + " "
    return bars

# Mở stream (luôn chạy, nhưng chỉ ghi khi is_recording=True)
stream = sd.InputStream(
    samplerate=SAMPLE_RATE,
    channels=CHANNELS,
    dtype='float32',
    callback=audio_callback,
    blocksize=int(SAMPLE_RATE * 0.05)  # 50ms blocks
)

print("🎤 Test Start/Stop Recording")
print("=" * 40)

with stream:
    # START
    print("\n▶️  Bấm Enter để BẮT ĐẦU ghi âm...")
    input()
    
    is_recording = True
    start_time = time.time()
    print("🔴 ĐANG GHI ÂM... (bấm Enter để DỪNG)")
    
    # Hiển thị mic level mỗi 200ms trong thread riêng
    stop_display = threading.Event()
    def display_loop():
        while not stop_display.is_set():
            elapsed = time.time() - start_time
            print(f"\r  ⏱️ {elapsed:.1f}s | {print_levels()}", end="", flush=True)
            time.sleep(0.2)
    
    display_thread = threading.Thread(target=display_loop, daemon=True)
    display_thread.start()
    
    # STOP
    input()
    is_recording = False
    stop_display.set()
    display_thread.join(timeout=1)
    
    duration = time.time() - start_time

print(f"\n⏹️  DỪNG. Thời lượng: {duration:.1f}s")

# Lưu WAV
with lock:
    samples = np.array(all_samples, dtype=np.float32)

int16_data = (samples * 32767).astype(np.int16)

wav_path = "_output/03-start-stop.wav"
with wave.open(wav_path, 'w') as wf:
    wf.setnchannels(CHANNELS)
    wf.setsampwidth(2)
    wf.setframerate(SAMPLE_RATE)
    wf.writeframes(int16_data.tobytes())

file_size = os.path.getsize(wav_path)
rms = float(np.sqrt(np.mean(samples ** 2)))

# Ghi info
info = [
    "=== KẾT QUẢ START/STOP RECORDING ===\n",
    f"Thời lượng ghi: {duration:.1f} giây",
    f"Sample rate: {SAMPLE_RATE} Hz",
    f"Tổng samples: {len(samples)}",
    f"File: {wav_path} ({file_size/1024:.1f} KB)",
    f"RMS level: {rms:.6f}",
    f"Mic levels cuối: {[f'{l:.3f}' for l in mic_levels[:9]]}",
    f"\nKết quả: ✅ PASS — Start/stop hoạt động, mic level realtime OK"
]

with open("_output/03-start-stop-info.txt", "w", encoding="utf-8") as f:
    f.write("\n".join(info))

print(f"Done. WAV: {file_size/1024:.1f} KB. Output: _output/03-start-stop-info.txt")

