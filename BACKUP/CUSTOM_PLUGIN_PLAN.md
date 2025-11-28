# 🔧 KẾ HOẠCH CUSTOM TAURI PLUGIN GLOBAL-SHORTCUT

**Ngày tạo:** 2025-11-28  
**Mục tiêu:** Custom plugin để hỗ trợ single keys và media keys  
**Phương pháp:** Local path override

---

## 📋 TÓM TẮT

Thay vì dùng plugin từ crates.io và npm registry, chúng ta sẽ:
1. Clone plugin source code về local
2. Link dự án `new` đến local plugin
3. Custom source code plugin theo nhu cầu
4. Maintain như một phần của dự án

---

## 🎯 MỤC TIÊU CUỐI CÙNG

Sau khi hoàn thành, plugin sẽ hỗ trợ:
- ✅ **Single keys:** F5, Space, KeyD (không cần modifier)
- ✅ **Media keys:** AudioVolumeUp, AudioVolumeDown, MediaPlayPause
- ✅ **Combinations:** Ctrl+T, Alt+F5 (như hiện tại)
- ✅ **Cross-platform:** Windows, macOS, Linux

---

## 📂 CẤU TRÚC THỨ MỤC SAU KHI SETUP

```
C:\Users\hokha\Desktop\autotrans\
├── new/                          # Dự án chính
│   ├── src-tauri/
│   │   └── Cargo.toml           # ← Sửa: path = "../../plugins-workspace/..."
│   └── package.json             # ← Sửa: "file:../plugins-workspace/..."
│
└── plugins-workspace/            # ← Clone về đây
    └── plugins/
        └── global-shortcut/
            ├── src/              # Rust source code
            │   └── lib.rs       # ← Sửa: parser, validator
            ├── guest-js/         # TypeScript source code
            │   └── index.ts     # ← Sửa: type definitions
            ├── Cargo.toml
            └── package.json
```

---

## 🚀 CÁC BƯỚC THỰC HIỆN

### **BƯỚC 1: Clone Plugin Repository** ⏰ ~2 phút

**Mục đích:** Tải source code plugin về local để có thể custom

**Commands:**
```bash
cd C:\Users\hokha\Desktop\autotrans
git clone --depth 1 --branch v2 https://github.com/tauri-apps/plugins-workspace.git
```

**Verify:**
```bash
# Kiểm tra file tồn tại
ls plugins-workspace\plugins\global-shortcut\src\lib.rs
ls plugins-workspace\plugins\global-shortcut\guest-js\index.ts
```

**Kết quả mong đợi:**
- ✅ Thư mục `plugins-workspace/` tồn tại
- ✅ File `plugins/global-shortcut/src/lib.rs` tồn tại
- ✅ File `plugins/global-shortcut/guest-js/index.ts` tồn tại

---

### **BƯỚC 2: Backup File Hiện Tại** ⏰ ~1 phút

**Mục đích:** Backup trước khi sửa để có thể rollback

**Commands:**
```bash
cd C:\Users\hokha\Desktop\autotrans\new

# Backup Rust config
copy src-tauri\Cargo.toml src-tauri\Cargo.toml.backup

# Backup JS config
copy package.json package.json.backup
```

**Verify:**
```bash
ls src-tauri\Cargo.toml.backup
ls package.json.backup
```

---

### **BƯỚC 3: Update Cargo.toml** ⏰ ~1 phút

**Mục đích:** Link Rust code đến local plugin

**File:** `new/src-tauri/Cargo.toml`

**Thay đổi:**
```toml
# TRƯỚC (dòng 24):
tauri-plugin-global-shortcut = "2"

# SAU:
tauri-plugin-global-shortcut = { path = "../../plugins-workspace/plugins/global-shortcut" }
```

**Note:** 
- Path là relative từ `new/src-tauri/` lên `autotrans/plugins-workspace/`
- Dùng forward slash `/` thay vì backslash `\` (Cargo yêu cầu)

---

### **BƯỚC 4: Update package.json** ⏰ ~1 phút

**Mục đích:** Link TypeScript code đến local plugin

**File:** `new/package.json`

**Thay đổi:**
```json
{
  "dependencies": {
    // TRƯỚC:
    "@tauri-apps/plugin-global-shortcut": "^2",
    
    // SAU:
    "@tauri-apps/plugin-global-shortcut": "file:../plugins-workspace/plugins/global-shortcut"
  }
}
```

**Note:**
- Path là relative từ `new/` lên `autotrans/plugins-workspace/`
- Dùng `file:` protocol

---

### **BƯỚC 5: Clean và Reinstall Dependencies** ⏰ ~2 phút

**Mục đích:** Xóa cache cũ và link local plugin

**Commands:**
```bash
cd C:\Users\hokha\Desktop\autotrans\new

# Clean node_modules và cargo cache
Remove-Item -Recurse -Force node_modules -ErrorAction SilentlyContinue
Remove-Item -Recurse -Force src-tauri\target -ErrorAction SilentlyContinue

# Reinstall
pnpm install
```

**Verify:**
```bash
# Check symlink created
ls node_modules\@tauri-apps\plugin-global-shortcut

# Should point to: ..\..\..\plugins-workspace\plugins\global-shortcut
```

**Kết quả mong đợi:**
- ✅ `node_modules/@tauri-apps/plugin-global-shortcut` là symlink đến local plugin
- ✅ Không có error trong quá trình install

---

### **BƯỚC 6: Build Rust Project** ⏰ ~30 giây - 1 phút

**Mục đích:** Compile với local plugin để verify linking đúng

**Commands:**
```bash
cd C:\Users\hokha\Desktop\autotrans\new\src-tauri
cargo build
```

**Kết quả mong đợi:**
- ✅ Compile thành công
- ✅ Log hiển thị: `Compiling tauri-plugin-global-shortcut (../../plugins-workspace/...)`
- ❌ Không có error linking

**Nếu có lỗi:**
- Kiểm tra path trong `Cargo.toml` có đúng không
- Kiểm tra file `plugins-workspace/plugins/global-shortcut/Cargo.toml` tồn tại
- Chạy `cargo clean` rồi build lại

---

### **BƯỚC 7: Build Frontend** ⏰ ~10 giây

**Mục đích:** Verify TypeScript types và imports đúng

**Commands:**
```bash
cd C:\Users\hokha\Desktop\autotrans\new
pnpm run build
```

**Kết quả mong đợi:**
- ✅ TypeScript compile thành công
- ✅ Không có type errors
- ✅ Vite build thành công

---

### **BƯỚC 8: Test Run App** ⏰ ~10 giây

**Mục đích:** Verify app chạy bình thường với local plugin

**Commands:**
```bash
cd C:\Users\hokha\Desktop\autotrans\new
pnpm run dev
```

**Test cases:**
1. ✅ App khởi động không có error
2. ✅ Register hotkey bình thường: `Ctrl+T`
3. ✅ Hotkey trigger thành công
4. ✅ Không có console errors về plugin

**Nếu có lỗi:**
- Check console logs
- Check browser devtools
- Check terminal logs cho Rust errors

---

## 📝 VERIFICATION CHECKLIST

Sau khi hoàn thành tất cả bước, verify:

### **File Structure:**
- [ ] `plugins-workspace/` folder tồn tại
- [ ] `plugins-workspace/plugins/global-shortcut/src/lib.rs` tồn tại
- [ ] `plugins-workspace/plugins/global-shortcut/guest-js/index.ts` tồn tại

### **Config Files:**
- [ ] `new/src-tauri/Cargo.toml` có `path = "../../plugins-workspace/..."`
- [ ] `new/package.json` có `"file:../plugins-workspace/..."`
- [ ] Backup files tồn tại (`.backup`)

### **Dependencies:**
- [ ] `pnpm install` không có error
- [ ] `node_modules/@tauri-apps/plugin-global-shortcut` là symlink
- [ ] Symlink trỏ đến local plugin folder

### **Build:**
- [ ] `cargo build` thành công
- [ ] `pnpm run build` thành công
- [ ] Không có compilation errors

### **Runtime:**
- [ ] `pnpm run dev` chạy thành công
- [ ] App khởi động không crash
- [ ] Hotkey registration hoạt động
- [ ] Hotkey trigger hoạt động

---

## 🔧 SAU KHI SETUP - CÁCH CUSTOM PLUGIN

Khi đã setup xong, bạn có thể custom plugin như sau:

### **1. Custom Rust Code (Parser & Validator)**

**File:** `plugins-workspace/plugins/global-shortcut/src/lib.rs`

**Ví dụ:** Allow single keys
```rust
// Tìm function parse_shortcut hoặc validate_shortcut
// Sửa logic để accept:
// - "F5" (single key, no modifier)
// - "AudioVolumeUp" (media key)
```

### **2. Custom TypeScript Types**

**File:** `plugins-workspace/plugins/global-shortcut/guest-js/index.ts`

**Ví dụ:** Update type definitions
```typescript
// Update ShortcutInput type to accept single keys
export type ShortcutInput = string; // Allow any string including "F5"
```

### **3. Rebuild sau khi sửa**

```bash
# Rebuild Rust
cd new/src-tauri
cargo build

# Rebuild TypeScript (nếu có changes)
cd ../plugins-workspace/plugins/global-shortcut
npm run build  # hoặc pnpm build

# Test
cd ../../new
pnpm run dev
```

---

## 🔄 ROLLBACK PLAN

Nếu có vấn đề, rollback về version gốc:

```bash
cd C:\Users\hokha\Desktop\autotrans\new

# Restore config files
copy src-tauri\Cargo.toml.backup src-tauri\Cargo.toml
copy package.json.backup package.json

# Clean và reinstall
Remove-Item -Recurse -Force node_modules
Remove-Item -Recurse -Force src-tauri\target
pnpm install

# Rebuild
cd src-tauri
cargo build
cd ..
pnpm run dev
```

---

## 📊 THỜI GIAN ƯỚC TÍNH

| Bước | Thời gian | Tích lũy |
|------|-----------|----------|
| Clone repo | 2 phút | 2 phút |
| Backup files | 1 phút | 3 phút |
| Update Cargo.toml | 1 phút | 4 phút |
| Update package.json | 1 phút | 5 phút |
| Reinstall deps | 2 phút | 7 phút |
| Build Rust | 1 phút | 8 phút |
| Build Frontend | 10 giây | 8.2 phút |
| Test run | 10 giây | 8.3 phút |
| **TOTAL** | **~8-10 phút** | |

---

## ⚠️ LƯU Ý QUAN TRỌNG

### **Git Ignore:**
Nếu commit vào git, thêm vào `.gitignore`:
```
# Plugin workspace - optional: có thể commit hoặc ignore
# plugins-workspace/
```

### **Team Collaboration:**
Nếu làm việc nhóm:
1. Commit `plugins-workspace/` vào git
2. Hoặc document rõ cách setup trong README

### **Update Plugin:**
Khi muốn update plugin upstream:
```bash
cd plugins-workspace
git pull origin v2

# Resolve conflicts nếu có custom changes
```

### **Production Build:**
Local plugin vẫn hoạt động bình thường cho production build:
```bash
pnpm tauri build
```

---

## 🎯 NEXT STEPS

Sau khi setup xong, bạn có thể:

1. **Test plugin hiện tại** - Verify mọi thứ hoạt động
2. **Phân tích source code** - Hiểu cách plugin hoạt động
3. **Plan custom changes** - Lên kế hoạch sửa gì
4. **Implement changes** - Bắt đầu custom
5. **Test thoroughly** - Test kỹ các changes

---

## 📚 TÀI LIỆU THAM KHẢO

- [Tauri Plugins Workspace](https://github.com/tauri-apps/plugins-workspace)
- [Global Hotkey Crate](https://github.com/tauri-apps/global-hotkey)
- [Keyboard Types Enum](https://docs.rs/keyboard-types/latest/keyboard_types/enum.Code.html)
- [Cargo Path Dependencies](https://doc.rust-lang.org/cargo/reference/specifying-dependencies.html#specifying-path-dependencies)

---

**Tác giả:** Droid AI  
**Cập nhật:** 2025-11-28  
**Status:** Ready to implement 🚀
