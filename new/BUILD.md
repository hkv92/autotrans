# 🏗️ Hướng dẫn Build autoTrans

## 📋 Tổng quan

Dự án có 2 script build chính:
- **`build.bat`** - Build Development (Debug mode)
- **`build-exe.bat`** - Build Production (Release mode)

---

## 🔧 build.bat - Development Build

### Chức năng
Build phiên bản **DEBUG** để phát triển và test tính năng.

### Output
```
new/bin/Debug/net8.0-windows/win-x64/autoTrans.exe
```

### Đặc điểm
- ✅ **Full logging** - Ghi log chi tiết vào `logs/test.log`
- ✅ **Multi-file** - Khoảng 25MB với nhiều file DLL
- ✅ **Fast build** - Build nhanh để test
- ✅ **Debug symbols** - Hỗ trợ debugging
- ✅ **Auto-run** - Tự động chạy app sau khi build
- ✅ **Console output** - Hiển thị log realtime

### Khi nào dùng
- Đang code tính năng mới
- Cần debug lỗi
- Test hotkey, UI changes
- Xem log chi tiết

### Cách chạy
```batch
cd new
build.bat
```

### Log files
- `logs/build.log` - Build output
- `logs/test.log` - Runtime log (khi app chạy)

---

## 📦 build-exe.bat - Production Build

### Chức năng
Build phiên bản **RELEASE** để phân phối cho người dùng.

### Output
```
new/publish/autoTrans.exe                    (Single-file EXE)
new/publish/installer/autoTrans-Setup.exe    (Installer - nếu có Inno Setup)
```

### Đặc điểm
- ✅ **Single-file EXE** - 1 file duy nhất (~158MB)
- ✅ **Self-contained** - Chứa tất cả dependencies
- ✅ **Minimal logging** - Chỉ log errors
- ✅ **Optimized** - Tối ưu performance
- ✅ **Portable** - Copy và chạy ngay
- ✅ **Installer** - Tạo setup.exe nếu có Inno Setup

### Khi nào dùng
- Release phiên bản mới
- Phân phối cho người dùng
- Tạo installer chuyên nghiệp
- Deploy lên production

### Cách chạy
```batch
cd new
build-exe.bat
```

### Output files
1. **`publish/autoTrans.exe`** (158MB)
   - Single-file executable
   - Chạy được ngay, không cần cài đặt
   - Self-contained (có .NET runtime)

2. **`publish/installer/autoTrans-Setup.exe`** (nếu có Inno Setup)
   - Professional installer
   - Cài vào Program Files
   - Tạo Start Menu shortcuts
   - Desktop icon (tùy chọn)
   - Khởi động cùng Windows (tùy chọn)
   - Uninstaller

---

## ⚙️ Yêu cầu hệ thống

### Build Requirements
- ✅ .NET 8.0 SDK
- ✅ Windows 10/11
- ⚠️ Inno Setup 6 (tùy chọn - chỉ cho installer)

### Kiểm tra .NET SDK
```batch
dotnet --version
```
Nên có: `8.0.x`

### Cài Inno Setup (Tùy chọn)
- Download: https://jrsoftware.org/isdl.php
- Chỉ cần nếu muốn tạo installer setup.exe
- Không bắt buộc - có thể dùng file EXE trực tiếp

---

## 🚀 Quy trình Build thông thường

### Development (hàng ngày)
```batch
# 1. Code tính năng mới
# 2. Build và test
cd new
build.bat

# 3. App tự động chạy, xem logs/test.log
# 4. Test tính năng
# 5. Lặp lại
```

### Release (khi phát hành)
```batch
# 1. Đảm bảo code stable
# 2. Update version trong autoTrans.csproj
# 3. Build production
cd new
build-exe.bat

# 4. Test file publish/autoTrans.exe
# 5. Phân phối
#    - Option A: Gửi file autoTrans.exe trực tiếp
#    - Option B: Gửi installer autoTrans-Setup.exe
```

---

## 📝 Cấu trúc Build

### Debug Build Structure
```
new/
├── bin/
│   └── Debug/
│       └── net8.0-windows/
│           └── win-x64/
│               ├── autoTrans.exe       (Main EXE)
│               ├── *.dll               (Dependencies)
│               └── runtimes/           (.NET runtime)
└── logs/
    ├── build.log                       (Build output)
    └── test.log                        (Runtime log)
```

### Release Build Structure
```
new/
├── publish/
│   ├── autoTrans.exe                  (158MB - Single file)
│   └── installer/
│       └── autoTrans-Setup.exe        (Installer)
└── logs/
    └── build.log                      (Build output)
```

---

## 🐛 Troubleshooting

### Lỗi: "dotnet command not found"
**Nguyên nhân:** Chưa cài .NET SDK
**Giải pháp:** Download từ https://dotnet.microsoft.com/download

### Lỗi: "Inno Setup không tìm thấy"
**Nguyên nhân:** Inno Setup chưa cài (không bắt buộc)
**Giải pháp:** 
- Bỏ qua nếu chỉ cần file EXE
- Hoặc cài Inno Setup từ https://jrsoftware.org/isdl.php

### Lỗi: "taskkill failed"
**Nguyên nhân:** App đang chạy nhưng không tắt được
**Giải pháp:**
```batch
# Tắt thủ công
taskkill /f /im autoTrans.exe
# Sau đó chạy lại build
```

### Build chậm hoặc lỗi cache
**Giải pháp:**
```batch
# Clean toàn bộ
dotnet clean
dotnet nuget locals all --clear
# Build lại
build.bat
```

---

## 🔍 Chi tiết kỹ thuật

### Debug vs Release Differences

| Feature | Debug (build.bat) | Release (build-exe.bat) |
|---------|-------------------|------------------------|
| Configuration | Debug | Release |
| Output | Multi-file | Single-file |
| Size | ~25MB | ~158MB |
| Logging | Full (`DEBUG_FULL_LOGGING`) | Minimal (`RELEASE_NO_LOGGING`) |
| Symbols | Yes | No |
| Optimization | No | Yes (`Optimize=true`) |
| Self-contained | No | Yes |
| Trimming | No | No (WPF không support) |

### Conditional Compilation

**Debug mode:**
```csharp
#if DEBUG_FULL_LOGGING
    // Full Serilog logging to logs/test.log
    Log.Logger = new LoggerConfiguration()
        .MinimumLevel.Information()
        .WriteTo.Console()
        .WriteTo.File("logs/test.log")
        .CreateLogger();
#endif
```

**Release mode:**
```csharp
#if RELEASE_NO_LOGGING
    // Minimal logging - chỉ Fatal errors
    Log.Logger = new LoggerConfiguration()
        .MinimumLevel.Fatal()
        .CreateLogger();
#endif
```

---

## 📌 Best Practices

### Development
1. ✅ Luôn chạy `build.bat` trước khi commit
2. ✅ Kiểm tra `logs/test.log` nếu có lỗi
3. ✅ Test hotkey và UI changes
4. ✅ Verify app chạy ở system tray

### Release
1. ✅ Update version trong `autoTrans.csproj`
2. ✅ Test kỹ với `build.bat` trước
3. ✅ Chạy `build-exe.bat` để tạo release
4. ✅ Test file `publish/autoTrans.exe` trên máy sạch
5. ✅ Tạo GitHub release với changelog

---

## 📞 Support

- GitHub Issues: https://github.com/hkv92/autotrans
- Log files: `new/logs/test.log`
- Build logs: `new/logs/build.log`

---

**Cập nhật lần cuối:** 2025-10-13  
**Phiên bản:** 0.1.0
