# 🐛 AutoTrans - Debug Guide

## 📁 Debug Files

| File | Purpose | When to Use |
|------|---------|-------------|
| `dev.bat` | Development mode | **Đang code, cần hot reload** |
| `build-debug.bat` | Build debug + run | **Test debug build với logs đầy đủ** |
| `run-debug.bat` | Run existing debug | **Chạy lại debug build có sẵn** |
| `logs.bat` | Run + save logs to file | **Thu thập logs để phân tích** |
| `build.bat` | Build release + run | **Test production build** |
| `TEST.bat` | Run release with logs | **Test release với console logs** |

---

## 🚀 Quy trình Debug

### **1. Đang develop (khuyên dùng)**
```cmd
dev.bat
```
- ✅ Hot reload (sửa code React tự động refresh)
- ✅ Console logs real-time (F12)
- ✅ Rust logs trong terminal
- ✅ Build nhanh (không optimize)
- ✅ React DevTools hoạt động

**Workflow:**
```
Sửa code → Save → Auto refresh → Xem logs
```

---

### **2. Test với debug build**
```cmd
build-debug.bat
```
- ✅ Build debug version (có debug symbols)
- ✅ RUST_LOG=debug (chi tiết logs)
- ✅ RUST_BACKTRACE=full (full error trace)
- ✅ Tự động run sau build

**Khi nào dùng:**
- Test performance
- Debug lỗi runtime
- Xem stack traces chi tiết

---

### **3. Chạy lại debug build**
```cmd
run-debug.bat
```
- ✅ Không rebuild (tiết kiệm thời gian)
- ✅ Full debug logs
- ✅ Dùng khi đã build xong

---

### **4. Thu thập logs ra file**
```cmd
logs.bat
```
- ✅ Tự động detect release/debug build
- ✅ Output ra `app.log`
- ✅ Append mode (không ghi đè)

**Dùng để:**
- Gửi logs cho người khác
- Phân tích lỗi sau này
- So sánh logs giữa các lần chạy

---

## 🔍 Debug theo tình huống

### **A. Lỗi compile (Build fails)**
```cmd
# Xem chi tiết lỗi Rust
cd src-tauri
cargo build
```

**Sửa:** Edit code Rust → Chạy lại build

---

### **B. Lỗi runtime (App crashes)**
```cmd
# Chạy với full logs
run-debug.bat
```

**Xem:**
1. Console window (Rust logs)
2. Tìm `ERROR` hoặc `PANIC`
3. Xem stack trace

---

### **C. Lỗi UI (React)**
```cmd
# Dev mode
dev.bat
```

**Xem:**
1. F12 → Console tab
2. React DevTools → Components
3. Network tab (API calls)

---

### **D. Hotkey không hoạt động**
```cmd
# Chạy với debug logs
run-debug.bat
```

**Kiểm tra logs:**
- `Hotkey registered: ...`
- `Hotkey triggered: ...`
- `Clipboard content: ...`

**Nếu không thấy logs → thêm logs vào code:**
```rust
// src-tauri/src/services/hotkey.rs
use log::info;

info!("Registering hotkey: {}", shortcut);
info!("Hotkey triggered!");
```

---

## 📊 Log Levels

### **RUST_LOG levels:**
```cmd
set RUST_LOG=error   # Chỉ errors
set RUST_LOG=warn    # Warnings + errors
set RUST_LOG=info    # Info + warnings + errors (default)
set RUST_LOG=debug   # Debug + info + warnings + errors
set RUST_LOG=trace   # Tất cả (rất chi tiết)
```

### **Specific modules:**
```cmd
set RUST_LOG=tauri=debug,app=trace
```

---

## 🛠️ Thêm logs vào code

### **Frontend (TypeScript)**
```typescript
// src/hooks/useTranslation.ts
console.log('[Translation] Starting:', text);
console.debug('[Translation] API response:', result);
console.error('[Translation] Failed:', error);
```

### **Backend (Rust)**
```rust
// src-tauri/src/services/translation.rs
use log::{debug, info, error};

info!("Translation started: {}", text);
debug!("API response: {:?}", response);
error!("Translation failed: {}", e);
```

**Chạy lại:**
```cmd
dev.bat  # Hoặc build-debug.bat
```

---

## 📝 Phân tích logs

### **Logs từ dev.bat:**
```
INFO  tauri::plugin::global_shortcut > Hotkey registered: Ctrl+Shift+T
INFO  app::translation > Translating: "Hello world"
DEBUG app::translation > API response: {"text":"Xin chào thế giới"}
```

### **Logs từ app.log:**
```
[2025-11-26 18:30:15] Starting AutoTrans...
[ERROR] Failed to register hotkey: AlreadyRegistered
[WARN] License file not found, starting trial
[INFO] Translation completed in 245ms
```

---

## 🎯 Best Practices

1. **Đang develop → `dev.bat`**
   - Hot reload nhanh nhất
   
2. **Test debug → `build-debug.bat`**
   - Có debug symbols đầy đủ
   
3. **Test production → `build.bat`**
   - Build release optimize
   
4. **Gặp lỗi → `logs.bat`**
   - Lưu logs ra file để phân tích

5. **Thêm logs vào code:**
   - Frontend: `console.log/debug/error`
   - Backend: `log::info/debug/error`

---

## 🚨 Troubleshooting

### **"Command not found: pnpm"**
```cmd
npm install -g pnpm
```

### **"Build failed: cargo not found"**
```cmd
# Install Rust
winget install Rustlang.Rustup
```

### **"Hot reload không hoạt động"**
```cmd
# Restart dev server
Ctrl+C → dev.bat
```

### **"Logs không hiển thị"**
```cmd
# Tăng log level
set RUST_LOG=debug
dev.bat
```

---

## 📞 Support

**Workflow chuẩn:**
```
1. Sửa code
2. Chạy dev.bat (xem lỗi ngay)
3. Fix lỗi
4. Test với build-debug.bat
5. OK → build.bat (production)
```

**Gặp lỗi:**
```
1. Chạy logs.bat
2. Gửi app.log để phân tích
3. Hoặc copy console output
```

---

**🎉 Happy Debugging!**
