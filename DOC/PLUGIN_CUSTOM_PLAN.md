# 🔧 KẾ HOẠCH CUSTOM PLUGIN GLOBAL-SHORTCUT

**Ngày tạo:** 2025-11-28  
**Mục tiêu:** Custom plugin để hỗ trợ tất cả loại phím tắt như 11old  
**Status:** Ready to implement

---

## 📊 PHÂN TÍCH PLUGIN HIỆN TẠI

### **🔍 Kiến trúc Plugin**

```
tauri-plugin-global-shortcut/
├── src/
│   ├── lib.rs                    # Main Rust code
│   └── error.rs                  # Error types
└── guest-js/
    └── index.ts                  # TypeScript bindings
```

### **🔗 Dependencies**

```toml
[dependencies]
global-hotkey = "0.7"             # Core hotkey library
  └── keyboard-types = "0.7"      # Key code definitions (Code enum)
```

### **📝 Cách hoạt động hiện tại**

**Flow:**
```
1. JavaScript: register("Ctrl+T", handler)
2. TypeScript: invoke('plugin:global-shortcut|register', {shortcuts: ["Ctrl+T"]})
3. Rust: parse_shortcut("Ctrl+T") 
   └─> Shortcut::from_str("Ctrl+T")  // Parser của global-hotkey crate
4. global-hotkey: Parse string → HotKey(Modifiers::CONTROL, Code::KeyT)
5. global-hotkey: Register với OS
6. OS: Trigger khi user nhấn Ctrl+T
7. global-hotkey: Event → Plugin → JavaScript handler
```

**Parser hiện tại (trong `global-hotkey` crate):**
- ✅ Hỗ trợ: "Ctrl+T", "Alt+F5", "Cmd+Shift+P"
- ❌ KHÔNG hỗ trợ: "F5" (alone), "AudioVolumeUp", "Phím 173"

**Lý do:**
- Parser yêu cầu **BẮT BUỘC có modifier** (Ctrl, Alt, Shift, Cmd)
- Validation reject single keys để tránh conflict với normal typing

---

## 🎯 FEATURES CẦN HỖ TRỢ (GIỐNG 11OLD)

### **1. Single Keys (Phím đơn lẻ)**
```
Input: "F5", "Space", "A", "Delete"
Expected: HotKey::new(None, Code::F5)
```

**Use cases:**
- F5: Refresh/reload action
- Space: Quick action
- Delete: Quick delete

**11old format:**
- "F5" → VK 0x74
- "Space" → VK 0x20
- "A" → VK 0x41

---

### **2. Media Keys (Phím media)**
```
Input: "AudioVolumeUp", "MediaPlayPause", "Phím 173"
Expected: HotKey::new(None, Code::AudioVolumeUp)
```

**Use cases:**
- Volume controls: Mute, Up, Down
- Media controls: Play/Pause, Next, Previous

**11old format:**
- "Phím 173" → Volume Mute (VK 0xAD)
- "Phím 174" → Volume Down (VK 0xAE)
- "Phím 175" → Volume Up (VK 0xAF)

**Mapping VK → keyboard-types::Code:**
```rust
173 (0xAD) → Code::AudioVolumeMute
174 (0xAE) → Code::AudioVolumeDown
175 (0xAF) → Code::AudioVolumeUp
179 (0xB3) → Code::MediaPlayPause
176 (0xB0) → Code::MediaTrackNext
177 (0xB1) → Code::MediaTrackPrevious
```

---

### **3. Combinations (Tổ hợp phím) - ĐÃ HỖ TRỢ**
```
Input: "Ctrl+T", "Alt+F5", "Ctrl+Shift+P"
Expected: HotKey::new(Modifiers::CONTROL, Code::KeyT)
Status: ✅ Plugin hiện tại đã hỗ trợ
```

---

### **4. Double Press (Nhấn đúp) - ADVANCED**
```
Input: "Double F5", "Double Space"
Expected: Custom detection logic
Note: global-hotkey KHÔNG hỗ trợ temporal patterns
```

**Phức tạp:**
- Cần detect 2 lần nhấn trong khoảng thời gian ngắn (~500ms)
- global-hotkey không có built-in support
- Cần custom logic riêng (tương tự Win32 mode hiện tại)

**Decision:** SKIP trong phase 1, implement sau nếu cần

---

## 🛠️ GIẢI PHÁP KỸ THUẬT

### **Approach 1: Custom Parser (RECOMMENDED)**

**Idea:** Custom parser string → HotKey trước khi gọi `global-hotkey`

**Changes needed:**

**1. File: `plugins-workspace/plugins/global-shortcut/src/lib.rs`**

**Thêm custom parser:**
```rust
// Thêm function mới sau fn parse_shortcut()
fn parse_shortcut_custom<S: AsRef<str>>(shortcut: S) -> Result<Shortcut> {
    let input = shortcut.as_ref().trim();
    
    // Try standard parser first (for combinations like "Ctrl+T")
    if let Ok(hotkey) = input.parse::<Shortcut>() {
        return Ok(hotkey);
    }
    
    // Custom parsing for single keys and media keys
    parse_single_key(input)
}

fn parse_single_key(input: &str) -> Result<Shortcut> {
    use global_hotkey::hotkey::Code;
    
    let code = match input.to_lowercase().as_str() {
        // Function keys
        "f1" => Code::F1,
        "f2" => Code::F2,
        "f3" => Code::F3,
        "f4" => Code::F4,
        "f5" => Code::F5,
        "f6" => Code::F6,
        "f7" => Code::F7,
        "f8" => Code::F8,
        "f9" => Code::F9,
        "f10" => Code::F10,
        "f11" => Code::F11,
        "f12" => Code::F12,
        
        // Special keys
        "space" => Code::Space,
        "enter" => Code::Enter,
        "delete" => Code::Delete,
        "backspace" => Code::Backspace,
        "tab" => Code::Tab,
        "escape" | "esc" => Code::Escape,
        
        // Arrow keys
        "up" | "arrowup" => Code::ArrowUp,
        "down" | "arrowdown" => Code::ArrowDown,
        "left" | "arrowleft" => Code::ArrowLeft,
        "right" | "arrowright" => Code::ArrowRight,
        
        // Media keys (friendly names)
        "volumeup" | "audioVolumeup" => Code::AudioVolumeUp,
        "volumedown" | "audiovolumedown" => Code::AudioVolumeDown,
        "volumemute" | "audiovolumemute" | "mute" => Code::AudioVolumeMute,
        "mediaplaypause" | "playpause" => Code::MediaPlayPause,
        "mediatracknext" | "next" => Code::MediaTrackNext,
        "mediatrackprevious" | "previous" | "prev" => Code::MediaTrackPrevious,
        "mediastop" | "stop" => Code::MediaStop,
        
        // Letters A-Z
        "a" => Code::KeyA,
        "b" => Code::KeyB,
        "c" => Code::KeyC,
        // ... (add all A-Z)
        "z" => Code::KeyZ,
        
        // Handle "Phím XXX" format (VK code trực tiếp)
        _ if input.to_lowercase().starts_with("phím ") => {
            let vk_str = input[5..].trim();
            if let Ok(vk_code) = vk_str.parse::<u32>() {
                return vk_to_code(vk_code)
                    .ok_or_else(|| Error::GlobalHotkey(format!("Unknown VK code: {}", vk_code)));
            } else {
                return Err(Error::GlobalHotkey(format!("Invalid VK format: {}", input)));
            }
        }
        
        _ => return Err(Error::GlobalHotkey(format!("Unknown key: {}", input)))
    };
    
    // Create HotKey with no modifiers
    Ok(Shortcut::new(None, code))
}

// Map VK code → keyboard-types::Code
fn vk_to_code(vk: u32) -> Option<Code> {
    use global_hotkey::hotkey::Code;
    
    match vk {
        // Function keys F1-F12
        0x70 => Some(Code::F1),
        0x71 => Some(Code::F2),
        0x72 => Some(Code::F3),
        0x73 => Some(Code::F4),
        0x74 => Some(Code::F5),
        0x75 => Some(Code::F6),
        0x76 => Some(Code::F7),
        0x77 => Some(Code::F8),
        0x78 => Some(Code::F9),
        0x79 => Some(Code::F10),
        0x7A => Some(Code::F11),
        0x7B => Some(Code::F12),
        
        // Letters A-Z
        0x41 => Some(Code::KeyA),
        0x42 => Some(Code::KeyB),
        // ... (add all A-Z: 0x41-0x5A)
        0x5A => Some(Code::KeyZ),
        
        // Special keys
        0x20 => Some(Code::Space),
        0x0D => Some(Code::Enter),
        0x2E => Some(Code::Delete),
        0x08 => Some(Code::Backspace),
        0x09 => Some(Code::Tab),
        0x1B => Some(Code::Escape),
        
        // Arrow keys
        0x26 => Some(Code::ArrowUp),
        0x28 => Some(Code::ArrowDown),
        0x25 => Some(Code::ArrowLeft),
        0x27 => Some(Code::ArrowRight),
        
        // Media keys
        0xAD => Some(Code::AudioVolumeMute),    // 173
        0xAE => Some(Code::AudioVolumeDown),    // 174
        0xAF => Some(Code::AudioVolumeUp),      // 175
        0xB0 => Some(Code::MediaTrackNext),     // 176
        0xB1 => Some(Code::MediaTrackPrevious), // 177
        0xB2 => Some(Code::MediaStop),          // 178
        0xB3 => Some(Code::MediaPlayPause),     // 179
        
        _ => None
    }
}
```

**2. Replace `parse_shortcut()` calls:**
```rust
// Line 254: Thay đổi
fn parse_shortcut<S: AsRef<str>>(shortcut: S) -> Result<Shortcut> {
    // OLD: shortcut.as_ref().parse().map_err(Into::into)
    // NEW: Use custom parser
    parse_shortcut_custom(shortcut)
}
```

---

**2. File: `plugins-workspace/plugins/global-shortcut/guest-js/index.ts`**

**Update documentation:**
```typescript
/**
 * Register a global shortcut or a list of shortcuts.
 *
 * Supported formats:
 * - Combinations: "Ctrl+T", "Alt+F5", "CmdOrControl+Shift+C"
 * - Single keys: "F5", "Space", "Delete"
 * - Media keys: "AudioVolumeUp", "MediaPlayPause", "Phím 173"
 *
 * @example
 * ```typescript
 * // Combination
 * await register('Ctrl+T', handler);
 * 
 * // Single key
 * await register('F5', handler);
 * 
 * // Media key
 * await register('AudioVolumeUp', handler);
 * await register('Phím 173', handler); // Volume Mute
 * ```
 */
```

---

### **Approach 2: Fork global-hotkey (NOT RECOMMENDED)**

**Lý do không khuyến nghị:**
- Phức tạp: Phải maintain toàn bộ crate
- Update khó: Khó sync với upstream
- Overkill: Chỉ cần custom parser wrapper

---

## 📋 IMPLEMENTATION PLAN

### **Phase 1: Core Features** ⏰ ~2-3 giờ

#### **Step 1: Backup original code** ⏰ 2 phút
```bash
cd C:\Users\hokha\Desktop\autotrans\plugins-workspace\plugins\global-shortcut\src
copy lib.rs lib.rs.original
```

#### **Step 2: Add custom parser functions** ⏰ 30 phút

**Add after line 256 in lib.rs:**
- `fn parse_shortcut_custom()`
- `fn parse_single_key()`
- `fn vk_to_code()`

**Complete mappings:**
- All function keys (F1-F24)
- All letters (A-Z)
- All special keys (Space, Enter, etc.)
- All media keys
- VK code mappings

#### **Step 3: Update parse_shortcut() function** ⏰ 2 phút

**Replace line 254-256:**
```rust
fn parse_shortcut<S: AsRef<str>>(shortcut: S) -> Result<Shortcut> {
    parse_shortcut_custom(shortcut)
}
```

#### **Step 4: Test compilation** ⏰ 5 phút
```bash
cd C:\Users\hokha\Desktop\autotrans\new\src-tauri
cargo build
```

**Expected:**
- ✅ No compilation errors
- ✅ Custom parser functions compile

#### **Step 5: Update TypeScript docs** ⏰ 10 phút

**File:** `guest-js/index.ts`
- Update JSDoc comments
- Add examples for single keys and media keys

#### **Step 6: Integration test** ⏰ 30 phút

**Create test file:** `new/test-custom-hotkeys.html`
```html
<script type="module">
import { register } from '@tauri-apps/plugin-global-shortcut';

// Test single keys
await register('F5', (e) => console.log('F5 pressed'));
await register('Space', (e) => console.log('Space pressed'));

// Test media keys
await register('AudioVolumeUp', (e) => console.log('Volume Up'));
await register('Phím 173', (e) => console.log('Volume Mute'));

// Test combinations (backward compatibility)
await register('Ctrl+T', (e) => console.log('Ctrl+T'));
</script>
```

**Test cases:**
1. ✅ Single key: Press F5 → logs "F5 pressed"
2. ✅ Media key: Press Volume Up → logs "Volume Up"
3. ✅ VK format: Press Volume Mute → logs "Volume Mute"
4. ✅ Combination: Press Ctrl+T → logs "Ctrl+T"
5. ✅ Error handling: Invalid key → error message

#### **Step 7: Update app integration** ⏰ 20 phút

**Update:** `new/src/hooks/useHotkey.ts`
```typescript
// Add type for shortcut format
export type ShortcutFormat = 
  | `${string}+${string}`  // Combinations: "Ctrl+T"
  | 'F1' | 'F2' | ... | 'F12'  // Function keys
  | 'Space' | 'Enter' | 'Delete' // Special keys
  | 'AudioVolumeUp' | 'AudioVolumeDown' | 'AudioVolumeMute' // Media keys
  | `Phím ${number}`; // VK codes
```

#### **Step 8: Documentation** ⏰ 20 phút

**Create:** `DOC/CUSTOM_HOTKEYS_USAGE.md`
- List all supported formats
- Examples for each type
- Migration guide from 11old

---

### **Phase 2: Advanced Features (OPTIONAL)** ⏰ ~4-6 giờ

#### **Double Press Detection**

**Approach:** Separate service (như Win32 mode hiện tại)
- Detect 2 presses within 500ms
- Emit custom event
- More complex, skip for now

---

## ✅ VERIFICATION CHECKLIST

### **Code Quality:**
- [ ] No compilation errors
- [ ] No warnings
- [ ] All type definitions correct
- [ ] Proper error handling

### **Functionality:**
- [ ] Single keys work (F5, Space, etc.)
- [ ] Media keys work (AudioVolumeUp, etc.)
- [ ] VK format works (Phím 173, etc.)
- [ ] Combinations still work (Ctrl+T, etc.)
- [ ] Error messages helpful

### **Compatibility:**
- [ ] Backward compatible với existing code
- [ ] TypeScript types correct
- [ ] No breaking changes

### **Testing:**
- [ ] Unit tests for parser (if possible)
- [ ] Manual testing cho tất cả formats
- [ ] Test on actual hardware (media keys)

---

## 🔄 ROLLBACK PLAN

Nếu có vấn đề:

```bash
cd C:\Users\hokha\Desktop\autotrans\plugins-workspace\plugins\global-shortcut\src
copy lib.rs.original lib.rs

cd C:\Users\hokha\Desktop\autotrans\new\src-tauri
cargo clean
cargo build
```

---

## 📊 EFFORT ESTIMATE

| Phase | Task | Time | Total |
|-------|------|------|-------|
| **Phase 1** | Add custom parser | 30m | |
| | Update parse function | 2m | |
| | Test compilation | 5m | |
| | Update TypeScript | 10m | |
| | Integration testing | 30m | |
| | App integration | 20m | |
| | Documentation | 20m | |
| | **Subtotal** | | **~2h** |
| **Phase 2** | Double press (optional) | 4-6h | |
| **TOTAL** | **Phase 1 only** | | **~2-3h** |

---

## 🎯 SUCCESS CRITERIA

### **Minimum (Phase 1):**
1. ✅ Register single keys: `register('F5', handler)`
2. ✅ Register media keys: `register('AudioVolumeUp', handler)`
3. ✅ Register VK codes: `register('Phím 173', handler)`
4. ✅ Backward compatible: `register('Ctrl+T', handler)` vẫn hoạt động

### **Ideal:**
5. ✅ Clear error messages cho invalid inputs
6. ✅ TypeScript type safety
7. ✅ Complete documentation
8. ✅ All test cases pass

---

## 🚀 NEXT STEPS

Sau khi hoàn thành:

1. **Test thoroughly** với tất cả formats
2. **Document** usage trong app
3. **Consider PR** về upstream Tauri (nếu muốn contribute)
4. **Monitor** performance và bugs

---

## 📚 REFERENCES

- [keyboard-types Code enum](https://docs.rs/keyboard-types/latest/keyboard_types/enum.Code.html)
- [global-hotkey crate](https://github.com/tauri-apps/global-hotkey)
- [11old SmartPureHotkeyService.cs](../11old/Services/Hotkeys/SmartPureHotkeyService.cs)
- [VK Codes Reference](https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes)

---

**Tác giả:** Droid AI  
**Cập nhật:** 2025-11-28  
**Status:** Ready for implementation 🚀
