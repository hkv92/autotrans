# AutoTrans MSI Installer

## 🎯 Mục đích
Tạo professional MSI installer cho AutoTrans với đầy đủ tính năng:
- Cài đặt vào `C:\Program Files\AutoTrans\`
- Start Menu shortcut
- Desktop shortcut (optional)
- Quick Launch shortcut (optional)
- Auto-start with Windows (optional)
- Add/Remove Programs entry
- Professional uninstall

## 📋 Yêu cầu
- **WiX Toolset v3.11+** phải được cài đặt
- **autoTrans.exe** đã được build (Release mode)
- **autotrans.ico** icon file

## 🚀 Cách sử dụng

### Option 1: Từ build.bat chính
```batch
cd new
build.bat
# Chọn [3] INSTALLER BUILD
```

### Option 2: Build trực tiếp
```batch
cd new/installer
build-installer.bat
```

## 📁 Cấu trúc files
```
installer/
├── AutoTrans.wxs          # WiX source file
├── AutoTrans.wixproj      # WiX project file
├── build-installer.bat    # Build script
├── README.md             # This file
└── output/
    └── AutoTransSetup.msi # Generated installer
```

## 🔧 WiX Toolset Installation

### Cách 1: Winget (Khuyến nghị)
```batch
winget install Microsoft.WiXToolset
```

### Cách 2: Download trực tiếp
- Truy cập: https://wixtoolset.org/releases/
- Download WiX Toolset v3.11 hoặc mới hơn
- Install với admin rights

### Cách 3: Visual Studio
- Install Visual Studio
- Add "WiX Toolset Visual Studio Extension"

## 📊 Installer Features

### 🎯 Core Features (Bắt buộc)
- ✅ Main application installation
- ✅ Start Menu shortcut
- ✅ Add/Remove Programs entry
- ✅ Proper uninstall support

### ⚙️ Optional Features (User chọn)
- 🔲 Desktop shortcut
- 🔲 Quick Launch shortcut  
- 🔲 Auto-start with Windows

### 📋 Installation Details
- **Install Path**: `C:\Program Files\AutoTrans\`
- **Start Menu**: `Start Menu > AutoTrans`
- **Registry**: `HKLM\Software\AutoTrans`
- **Uninstall**: Control Panel > Add/Remove Programs

## 🐛 Troubleshooting

### Lỗi: "WiX Toolset not found"
```
[ERROR] WiX Toolset khong duoc cai dat!
```
**Giải pháp**: Cài đặt WiX Toolset theo hướng dẫn trên

### Lỗi: "autoTrans.exe not found"
```
[ERROR] Khong tim thay autoTrans.exe!
```
**Giải pháp**: 
1. `cd ..` (về thư mục new)
2. `build.bat`
3. Chọn [2] RELEASE BUILD
4. Sau đó chọn [3] INSTALLER BUILD

### Lỗi: "Candle compilation failed"
**Giải pháp**:
- Kiểm tra AutoTrans.wxs syntax
- Đảm bảo icon file tồn tại
- Restart command prompt với admin rights

### Lỗi: "Light linking failed"
**Giải pháp**:
- Kiểm tra WixUIExtension có sẵn
- Đảm bảo không có process nào đang dùng output file
- Clean output folder và build lại

## 📈 Version History
- **v0.1**: Initial MSI installer với WiX Toolset
- Features: Start Menu, Desktop, Quick Launch, Auto-start
- Professional installation experience
