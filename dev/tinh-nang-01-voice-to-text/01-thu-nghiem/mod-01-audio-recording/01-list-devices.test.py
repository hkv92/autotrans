# File: 01-list-devices.test.py
# Mục tiêu: Chứng minh có thể liệt kê audio input devices trên máy
# Input: Không cần (đọc từ hệ thống)
# Output: _output/01-list-devices.txt (danh sách mic)
# Tiêu chí pass: Tìm được ít nhất 1 input device, hiển thị tên + ID

import os
import sounddevice as sd

os.makedirs("_output", exist_ok=True)

# Lấy tất cả devices
devices = sd.query_devices()
default_input = sd.default.device[0]  # index của default input

lines = []
lines.append("=== DANH SÁCH AUDIO INPUT DEVICES ===\n")
lines.append(f"Default input device index: {default_input}\n")
lines.append(f"Tổng số devices: {len(devices)}\n")
lines.append("-" * 60 + "\n")

input_count = 0
for i, dev in enumerate(devices):
    if dev['max_input_channels'] > 0:
        input_count += 1
        is_default = " [DEFAULT]" if i == default_input else ""
        lines.append(f"ID: {i}{is_default}")
        lines.append(f"  Tên: {dev['name']}")
        lines.append(f"  Input channels: {dev['max_input_channels']}")
        lines.append(f"  Sample rate mặc định: {dev['default_samplerate']}")
        lines.append(f"  Host API: {sd.query_hostapis(dev['hostapi'])['name']}")
        lines.append("")

lines.append("-" * 60)
lines.append(f"\nTổng input devices: {input_count}")
lines.append(f"Kết quả: {'✅ PASS' if input_count > 0 else '❌ FAIL'} — {'Tìm thấy' if input_count > 0 else 'Không tìm thấy'} {input_count} mic")

output_text = "\n".join(lines)

with open("_output/01-list-devices.txt", "w", encoding="utf-8") as f:
    f.write(output_text)

print(f"Done. Found {input_count} input devices. Output: _output/01-list-devices.txt")

