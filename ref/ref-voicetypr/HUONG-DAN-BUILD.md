# VoiceTypr - Hướng Dẫn Build

## 🚀 Có 2 cách chạy VoiceTypr

### 1️⃣ **Development Mode** (Cho coding/debug)
```cmd
build.bat
```
- ✅ Hot-reload khi code thay đổi
- ✅ Xem logs và errors real-time
- ⚠️ **Console PHẢI mở** - App sẽ tắt nếu đóng console
- 📝 Dùng để development và testing

### 2️⃣ **Production Build** (App độc lập)
```cmd
build-release.bat
```
- ✅ Tạo file `.exe` độc lập
- ✅ **Có thể đóng console** - App chạy riêng biệt
- ✅ Tối ưu performance
- ⏱️ Build mất ~5-10 phút
- 📦 Tạo installer tại: `src-tauri\target\release\bundle\nsis\`

Sau khi build xong, chạy lại nhanh bằng:
```cmd
run-release.bat
```

---

## ❓ Tại sao app tắt khi đóng console?

**Development mode (`build.bat`):**
```
Console → pnpm tauri dev → Vite + Cargo → VoiceTypr
```
Khi đóng Console → **Tất cả process con đều tắt theo**

**Production build (`build-release.bat`):**
```
voicetypr.exe (độc lập, không phụ thuộc console)
```
Có thể đóng console, app vẫn chạy! ✨

---

## 📋 Yêu cầu hệ thống

Các dependencies đã được cài đặt:
- ✅ Node.js + pnpm
- ✅ Rust & Cargo (1.91.1)
- ✅ LLVM/Clang (21.1.6)
- ✅ Vulkan SDK (1.4.328.1)
- ✅ CMake (4.2.0)

---

## 🔧 Các file batch

| File | Mục đích | Console cần mở? |
|------|----------|-----------------|
| `build.bat` | Development mode với hot-reload | ✅ Bắt buộc |
| `build-release.bat` | Build production executable | ❌ Tắt được sau khi build |
| `run-release.bat` | Chạy production build đã tạo | ❌ Tắt được ngay |

---

## 🎯 Workflow khuyên dùng

### Khi coding:
```cmd
1. build.bat
2. Code và test
3. Console mở liên tục để xem logs
4. Ctrl+C để dừng
```

### Khi muốn dùng app bình thường:
```cmd
1. build-release.bat (chỉ build 1 lần)
2. run-release.bat (chạy lại bao nhiêu lần cũng được)
3. Đóng console thoải mái
```

---

## 📝 Các lệnh khác

### Chạy tests:
```cmd
pnpm test                    # Frontend tests
cd src-tauri && cargo test   # Backend tests
```

### Code quality:
```cmd
pnpm lint                    # Check linting
pnpm typecheck               # Type checking
```

---

## ⏱️ Thời gian build

| Loại | Lần đầu | Lần sau |
|------|---------|---------|
| Development (`build.bat`) | ~5 phút | ~30 giây |
| Production (`build-release.bat`) | ~10 phút | ~8 phút |
| Run production (`run-release.bat`) | - | Tức thì |
