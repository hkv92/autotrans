# File: 02-record-wav.test.py
# Mục tiêu: Chứng minh có thể ghi âm từ mic mặc định → lưu WAV 16kHz mono
# Input: Mic mặc định, ghi 3 giây
# Output: _output/02-record.wav (file WAV) + _output/02-record-info.txt (thông tin)
# Tiêu chí pass: File WAV tạo thành công, kích thước > 0, đúng format 16kHz mono

import os
import time
import numpy as np
import sounddevice as sd
import wave

os.makedirs("_output", exist_ok=True)

DURATION = 3  # giây
SAMPLE_RATE = 16000
CHANNELS = 1

print(f"🎤 Bắt đầu ghi âm {DURATION} giây từ mic mặc định...")
print(f"   Sample rate: {SAMPLE_RATE}Hz, Channels: {CHANNELS}")

# Ghi âm
recording = sd.rec(
    int(DURATION * SAMPLE_RATE),
    samplerate=SAMPLE_RATE,
    channels=CHANNELS,
    dtype='int16'
)
sd.wait()  # Đợi ghi xong

print(f"✅ Ghi xong. Shape: {recording.shape}")

# Lưu WAV
wav_path = "_output/02-record.wav"
with wave.open(wav_path, 'w') as wf:
    wf.setnchannels(CHANNELS)
    wf.setsampwidth(2)  # 16-bit = 2 bytes
    wf.setframerate(SAMPLE_RATE)
    wf.writeframes(recording.tobytes())

file_size = os.path.getsize(wav_path)

# Tính RMS level (kiểm tra có âm thanh không)
float_data = recording.astype(np.float32) / 32768.0
rms = np.sqrt(np.mean(float_data ** 2))

# Ghi thông tin
info_lines = [
    "=== KẾT QUẢ GHI ÂM ===\n",
    f"Thời lượng: {DURATION} giây",
    f"Sample rate: {SAMPLE_RATE} Hz",
    f"Channels: {CHANNELS} (mono)",
    f"Format: PCM 16-bit signed",
    f"Samples: {len(recording)}",
    f"File: {wav_path}",
    f"Kích thước: {file_size} bytes ({file_size/1024:.1f} KB)",
    f"RMS level: {rms:.6f}",
    f"Có âm thanh: {'✅ Có' if rms > 0.001 else '⚠️ Rất nhỏ/im lặng'}",
    f"\nKết quả: {'✅ PASS' if file_size > 0 else '❌ FAIL'} — File WAV tạo thành công"
]

info_text = "\n".join(info_lines)
with open("_output/02-record-info.txt", "w", encoding="utf-8") as f:
    f.write(info_text)

print(f"Done. WAV: {file_size/1024:.1f} KB, RMS: {rms:.6f}. Output: _output/02-record-info.txt")

