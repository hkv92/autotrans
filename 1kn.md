# KINH NGHIỆM LẬP TRÌNH

## 02/09/2025 - Hệ thống hiển thị VK codes cho phím đặc biệt

**🔍 BẢN CHẤT VẤN ĐỀ**: Phím đặc biệt (VK_255, media keys, browser keys) hiển thị tên thân thiện thay vì mã VK, gây khó khăn cho debug và technical users.

### **🎯 TÌNH HUỐNG CỤ THỂ**:

**Yêu cầu**: Khi ấn VK_255 (Fn key) → Hiển thị "VK_255" thay vì "Fn"

**Vấn đề hiện tại**:
- **VK_255** → Hiển thị "Fn" (user-friendly)
- **VK_173** → Hiển thị "VolumeMute" (user-friendly)
- **VK_180** → Hiển thị "LaunchMail" (user-friendly)

**Yêu cầu mới**:
- **VK_255** → Hiển thị "VK_255" (technical)
- **VK_173** → Hiển thị "VK_173" (technical)
- **VK_180** → Hiển thị "VK_180" (technical)

### **🔍 PHÂN TÍCH HỆ THỐNG**:

#### **1. KIẾN TRÚC HIỂN THỊ PHÍM**:
```
Hardware Key Press
       ↓
LowLevelKeyboardHook (VK code detection)
       ↓
GetVirtualKeyName(vkCode) → Display name
       ↓
ShortcutInputDialog (UI display)
```

#### **2. LOGIC MAPPING HIỆN TẠI**:
```csharp
// LowLevelKeyboardHook.cs - GetVirtualKeyName()
private static string GetVirtualKeyName(int vkCode) {
    return vkCode switch {
        0xFF => "Fn",           // User-friendly
        0xAD => "VolumeMute",   // User-friendly
        0xB4 => "LaunchMail",   // User-friendly
        _ => $"VK_{vkCode:X2}"  // Fallback to VK code
    };
}
```

#### **3. LUỒNG XỬ LÝ TRONG DIALOG**:
```csharp
// ShortcutInputDialog.cs - OnLowLevelKeyDown()
var wpfKey = VirtualKeyToWpfKey(e.VirtualKeyCode);
if (wpfKey != null) {
    // WPF có mapping → Xử lý bình thường
    ProcessKeyPress(wpfKey.Value);
} else {
    // WPF không có mapping → Dùng e.KeyName từ hook
    _orderedKeys.Add(e.KeyName); // ← Dùng tên từ GetVirtualKeyName()
}
```

### **✅ GIẢI PHÁP THỰC HIỆN**:

#### **1. SỬA MAPPING TRONG GetVirtualKeyName()**:
```csharp
// TRƯỚC (User-friendly):
0xFF => "Fn",           // VK_255
0x5D => "Apps",         // VK_93
0xAD => "VolumeMute",   // VK_173
0xAE => "VolumeDown",   // VK_174
0xB4 => "LaunchMail",   // VK_180

// SAU (Technical VK codes):
0xFF => "VK_255",       // Function key
0x5D => "VK_93",        // Context menu key
0xAD => "VK_173",       // VolumeMute
0xAE => "VK_174",       // VolumeDown
0xB4 => "VK_180",       // LaunchMail
```

#### **2. PHẠM VI THAY ĐỔI**:
- **Media Keys**: VK_173-179 (Volume, Media controls)
- **Browser Keys**: VK_166-172 (Browser navigation)
- **Application Keys**: VK_180-183 (Launch applications)
- **Special Keys**: VK_255, VK_93, VK_95 (Fn, Apps, Sleep)

#### **3. LOGIC KHÔNG THAY ĐỔI**:
- **Common keys**: A-Z, 0-9, F1-F12 → Vẫn hiển thị tên bình thường
- **Modifier keys**: Ctrl, Shift, Alt → Vẫn hiển thị tên bình thường
- **Fallback logic**: Vẫn dùng `$"VK_{vkCode:X2}"` cho unknown keys

### **🎯 KẾT QUẢ HOÀN CHỈNH**:

#### **✅ PHÍM THÔNG DỤNG (Không đổi)**:
```
A, B, C → "A", "B", "C"
F1, F2 → "F1", "F2"
Ctrl, Shift → "Ctrl", "Shift"
Space, Enter → "Space", "Enter"
```

#### **✅ PHÍM ĐẶC BIỆT (Đã đổi)**:
```
VK_255 (Fn) → "VK_255"
VK_173 (Volume Mute) → "VK_173"
VK_174 (Volume Down) → "VK_174"
VK_175 (Volume Up) → "VK_175"
VK_180 (Launch Mail) → "VK_180"
```

### **🔄 LUỒNG XỬ LÝ HOÀN CHỈNH**:

1. **User ấn VK_255** (Fn key)
2. **LowLevelKeyboardHook** detect VK code 255
3. **GetVirtualKeyName(255)** → return "VK_255"
4. **ShortcutInputDialog** nhận `e.KeyName = "VK_255"`
5. **VirtualKeyToWpfKey(255)** → return null (không có WPF mapping)
6. **Fallback logic** → Sử dụng `e.KeyName` trực tiếp
7. **UI hiển thị** → "VK_255"

### **🎯 BÀI HỌC QUAN TRỌNG**:

1. **2 loại hiển thị**: User-friendly vs Technical - tùy theo audience
2. **Centralized mapping**: Tất cả VK code mapping ở 1 chỗ (GetVirtualKeyName)
3. **Fallback strategy**: Luôn có fallback cho unknown keys
4. **Consistent approach**: Áp dụng đồng nhất cho tất cả special keys
5. **Debug-friendly**: VK codes giúp debug và technical analysis

### **💡 KHI NÀO DÙNG**:

**Technical display (VK codes)**:
- Debug tools, developer utilities
- Power user applications
- System monitoring tools
- Keyboard testing applications

**User-friendly display (tên thân thiện)**:
- End-user applications
- Gaming software
- Productivity tools
- General consumer software

### **⚡ IMPLEMENTATION TIPS**:

1. **Centralize mapping**: Đặt tất cả VK mapping ở 1 method
2. **Consistent format**: Dùng format "VK_XXX" cho tất cả special keys
3. **Preserve common keys**: Giữ nguyên hiển thị cho phím thông dụng
4. **Document changes**: Ghi rõ lý do thay đổi trong comments
5. **Test thoroughly**: Test tất cả special keys sau khi thay đổi

---

## 02/09/2025 - Hệ thống thiết lập phím tắt thông minh hoàn chỉnh

**🔍 BẢN CHẤT VẤN ĐỀ**: Xây dựng hệ thống nhập phím tắt thông minh với logic phức tạp, xử lý mọi trường hợp input và hiển thị nhất quán.

### **🎯 TỔNG QUAN HỆ THỐNG**:

**Thành phần chính**:
- **ShortcutInputDialog**: Dialog nhập phím tắt với Label (không phải TextBox)
- **GlobalKeyboardHook**: Hook low-level để capture mọi phím
- **Smart Logic Engine**: Xử lý logic thông minh cho mọi trường hợp
- **Display Sync System**: Đồng bộ hiển thị giữa dialog và main window

### **🎹 PHÂN LOẠI PHÍM VÀ XỬ LÝ**:

#### **1. SINGLE KEYS (Phím đơn)**:
```
✅ ĐƯỢC PHÉP:
- Chữ cái: A, B, C, ..., Z
- Số: 1, 2, 3, ..., 0
- Function: F1, F2, ..., F12
- Đặc biệt: Space, Enter, Tab, Esc

❌ KHÔNG ĐƯỢC PHÉP:
- Modifier đơn lẻ: Ctrl, Shift, Alt (trừ khi là single modifier)

🔄 LOGIC:
- Ấn A → Hiển thị "A" ngay lập tức
- Ấn A → Ấn B → Hiển thị "B" (thay thế A)
- Clear và thay thế cho mọi single key
```

#### **2. SINGLE MODIFIERS (Modifier đơn)**:
```
✅ ĐƯỢC PHÉP:
- Ctrl, Shift, Alt, Win (từng cái một)

🔄 LOGIC:
- Ấn Ctrl → Hiển thị "Ctrl"
- Ấn Ctrl → Ấn Shift → Hiển thị "Shift" (thay thế)
- Sequential modifier luôn thay thế
```

#### **3. DOUBLE-PRESS (Ấn nhanh 2 lần)**:
```
✅ ĐƯỢC PHÉP:
- Double Ctrl, Double Shift, Double Alt, Double Win

🔄 LOGIC:
- Ấn nhanh Ctrl+Ctrl → Hiển thị "Double Ctrl"
- Timing detection: < 500ms giữa 2 lần ấn
- Session reset sau double-press
- Double Ctrl → Ấn A → Hiển thị "A" (thay thế)

🎨 HIỂN THỊ:
- Internal: ["Ctrl", "Ctrl"]
- Display: "Double Ctrl" (format đẹp)
- Save/Load: "Double Ctrl" (nhất quán)
```

#### **4. TRUE COMBINATIONS (Ấn giữ cùng lúc)**:
```
✅ ĐƯỢC PHÉP:
- 2 phím: Ctrl+A, Shift+F1, Alt+Tab
- 3 phím: Ctrl+Shift+T, Ctrl+Alt+Del
- Modifier + Modifier: Ctrl+Shift, Ctrl+Alt

❌ KHÔNG ĐƯỢC PHÉP:
- 4+ phím: Ctrl+Shift+Alt+T
- Non-modifier + Non-modifier: A+B, F1+F2
- Non-modifier + Modifier: A+Ctrl (sequential)

🔄 LOGIC:
- Phải ấn giữ cùng lúc (không sequential)
- Modifier phải đi trước non-modifier
- 3 phím phải có ít nhất 2 modifier
```

### **🧠 SMART LOGIC ENGINE**:

#### **1. SESSION TRACKING**:
```csharp
private readonly HashSet<Key> _currentlyPressed = new();  // Phím đang ấn
private readonly List<string> _orderedKeys = new();       // Thứ tự hiển thị
private readonly Dictionary<Key, int> _sessionCount = new(); // Đếm trong session
private bool _hasStartedNewInput = false; // Flag session mới
```

#### **2. DOUBLE-PRESS DETECTION**:
```csharp
// Timing-based detection
private readonly Dictionary<Key, DateTime> _lastKeyPressTime = new();
private readonly Dictionary<Key, DateTime> _lastKeyReleaseTime = new();

// Logic: Ấn → Thả → Ấn lại trong < 500ms
var timeSinceLastRelease = now - _lastKeyReleaseTime[key];
var isDoublePressDetected = timeSinceLastRelease.TotalMilliseconds < 500;
```

#### **3. SMART CLEAR LOGIC**:
```csharp
// True single key → Clear và thay thế
if (_currentlyPressed.Count == 1 && !isModifier) {
    _orderedKeys.Clear();
    _orderedKeys.Add(keyName);
}

// Sequential modifier → Clear và thay thế
if (_currentlyPressed.Count == 1 && isModifier) {
    _orderedKeys.Clear();
    _orderedKeys.Add(keyName);
}
```

#### **4. MODIFIER HOLD & REPLACE**:
```csharp
// Giữ Ctrl+A, thả A, ấn B → "Ctrl+B"
var hasModifierCurrentlyPressed = _currentlyPressed.Any(IsModifierKey);
if (hasModifierCurrentlyPressed && hasNonModifierInCombination) {
    _orderedKeys.RemoveAll(key => !IsModifierKeyName(key)); // Remove A
    _orderedKeys.Add(keyName); // Add B
}
```

### **🚫 CÁC TRƯỜNG HỢP BỊ REJECT**:

#### **1. SEQUENTIAL INVALID**:
```
❌ A → Ctrl: Non-modifier trước, modifier sau
❌ Z → Shift: Non-modifier trước, modifier sau
❌ F1 → Alt: Non-modifier trước, modifier sau

🔄 LOGIC: Sequential press với non-modifier trước → REJECT modifier
```

#### **2. NON-MODIFIER PROTECTION**:
```
❌ A + Ctrl: Giữ A, ấn Ctrl → Vẫn hiển thị "A"
❌ F1 + Shift: Giữ F1, ấn Shift → Vẫn hiển thị "F1"

🔄 LOGIC: Đã có non-modifier → REJECT mọi phím tiếp theo
```

#### **3. INVALID COMBINATIONS**:
```
❌ A+B: 2 non-modifier
❌ F1+F2: 2 function key
❌ Ctrl+Shift+Alt+T: 4 phím (quá nhiều)
❌ A+B+C: 3 non-modifier

🔄 LOGIC: Validation rules reject invalid combinations
```

### **🎨 DISPLAY SYNC SYSTEM**:

#### **1. DIALOG DISPLAY**:
```csharp
// Format đẹp trong dialog
private string FormatShortcutDisplay(List<string> keys) {
    if (keys.Count == 2 && keys[0] == keys[1]) {
        return $"Double {keys[0]}"; // "Ctrl+Ctrl" → "Double Ctrl"
    }
    return string.Join("+", keys); // "Ctrl+A"
}
```

#### **2. SAVE/LOAD CONSISTENCY**:
```csharp
// Dialog trả về format gốc
Result = string.Join("+", _orderedKeys); // "Ctrl+Ctrl"

// Main window format lại
var shortcut = FormatShortcutForDisplay(dialog.Result); // "Double Ctrl"

// Parse ngược khi load
if (shortcut.StartsWith("Double ")) {
    var keyName = shortcut.Substring(7);
    _orderedKeys.Add(keyName);
    _orderedKeys.Add(keyName); // ["Ctrl", "Ctrl"]
}
```

### **🔧 FOCUS MANAGEMENT**:

#### **1. DIALOG FOCUS EVENTS**:
```csharp
// Handle focus lost/gained
Deactivated += (s, e) => StopCapture();
Activated += (s, e) => StartCapture();

// Auto start hook khi StartCapture
private void StartCapture() {
    _isCapturing = true;
    _keyboardHook.StartHook(); // Không cần TextBox focus
}
```

### **📋 VALIDATION RULES**:

#### **1. COMBINATION VALIDATION**:
```csharp
private bool IsValidCombination(List<string> keys) {
    return keys.Count switch {
        1 => true, // Single key luôn OK
        2 => keys.Any(IsModifierKeyName), // 2 phím: ít nhất 1 modifier
        3 => keys.Count(IsModifierKeyName) >= 2, // 3 phím: ít nhất 2 modifier
        _ => false // 4+ phím: không OK
    };
}
```

### **🎯 TEST CASES TOÀN DIỆN**:

#### **✅ VALID CASES**:
```
1. Single Keys:
   - A → "A"
   - F1 → "F1"
   - Space → "Space"

2. Single Modifiers:
   - Ctrl → "Ctrl"
   - Shift → "Shift"

3. Sequential Replace:
   - A → B → "B"
   - Ctrl → Shift → "Shift"
   - A → Ctrl → "Ctrl"

4. Double Press:
   - Ctrl+Ctrl (nhanh) → "Double Ctrl"
   - Shift+Shift (nhanh) → "Double Shift"

5. True Combinations:
   - Ctrl+A (giữ cùng lúc) → "Ctrl+A"
   - Ctrl+Shift (giữ cùng lúc) → "Ctrl+Shift"
   - Ctrl+Shift+T (giữ cùng lúc) → "Ctrl+Shift+T"

6. Modifier Hold & Replace:
   - Giữ Ctrl+A, thả A, ấn B → "Ctrl+B"
   - Giữ Ctrl+A, ấn Shift → "Ctrl+Shift"
```

#### **❌ INVALID CASES (BỊ REJECT)**:
```
1. Sequential Invalid:
   - A → Ctrl → Vẫn "A" (reject Ctrl)
   - Z → Shift → Vẫn "Z" (reject Shift)

2. Non-modifier Protection:
   - Giữ A + ấn Ctrl → Vẫn "A" (reject Ctrl)
   - Giữ F1 + ấn Shift → Vẫn "F1" (reject Shift)

3. Invalid Combinations:
   - A+B → Không tạo được
   - Ctrl+Shift+Alt+T → Quá 3 phím
```

### **🔄 FOCUS SCENARIOS**:
```
1. Mở dialog → Nhập phím → OK ✅
2. Click ra ngoài → Click lại → Nhập phím → OK ✅
3. Minimize → Restore → Nhập phím → OK ✅
```

### **💾 SAVE/LOAD SCENARIOS**:
```
1. Tạo "Double Ctrl" → Save → TextBox hiển thị "Double Ctrl" ✅
2. Restart app → Load → TextBox hiển thị "Double Ctrl" ✅
3. Mở lại dialog → Hiển thị "Double Ctrl" ✅
4. Edit trong dialog → Vẫn hoạt động bình thường ✅
```

### **🎯 BÀI HỌC QUAN TRỌNG**:

1. **Smart Logic**: Phân biệt rõ sequential vs simultaneous press
2. **Session Tracking**: Dùng `_currentlyPressed` để detect true combination
3. **Timing Detection**: Double-press cần timing < 500ms
4. **Protection Logic**: Non-modifier protect khỏi modifier invasion
5. **Display Consistency**: Format đẹp ở UI, format gốc ở logic
6. **Focus Management**: Auto restart hook khi dialog được focus
7. **Universal Replace**: Sequential press luôn thay thế
8. **Validation Rules**: 1 key OK, 2 key cần 1+ modifier, 3 key cần 2+ modifier

### **🔧 KHI NÀO DÙNG**:
- Mọi ứng dụng cần nhập phím tắt phức tạp
- Game settings, IDE shortcuts, productivity tools
- Cần xử lý double-press và modifier combinations
- Cần hiển thị nhất quán giữa dialog và main UI

### **⚡ PERFORMANCE**:
- Low-level hook chỉ active khi dialog mở
- Smart clear logic tránh memory leak
- Timing detection với dictionary cache
- Session reset tự động sau double-press

## 31/08/2025 - Đồng bộ hóa nhiều hệ thống mapping dữ liệu

**🔍 BẢN CHẤT VẤN ĐỀ**: Nhiều hệ thống xử lý cùng dữ liệu nhưng dùng logic mapping khác nhau, dẫn đến không đồng bộ và logic vô lý.

### **🧩 PHÂN TÍCH THÀNH PHẦN**:
- **Dialog Capture System**: Nhận input từ user, hiển thị shortcut với enhanced mapping (VK_190 → ".")
- **ShortcutService Matching System**: So sánh shortcut với input thực tế, dùng raw VK mapping (VK_190 → "VK_190")
- **Mâu thuẫn**: Dialog lưu "." nhưng Service tìm "VK_190" → Không match → Logic vô lý

### **⚡ CÁC CÁCH XỬ LÝ**:
1. **WPF System**: Xử lý A-Z, 0-9, modifiers với WPF Key enum
2. **VK Scan System**: Xử lý punctuation, arrow keys với VK codes
3. **Vấn đề**: 2 hệ thống dùng 2 bộ mapping khác nhau cho cùng 1 phím

### **🎯 MÔ HÌNH TỔNG QUÁT**:
**Pattern**: "Nhiều đường xử lý không đồng bộ mapping"
**Nguyên lý**: "Single Source of Truth" bị vi phạm - cùng 1 phím có 2 cách biểu diễn
**Dấu hiệu**: Set single-press nhưng phải double-press mới hoạt động

### **✅ GIẢI PHÁP TỔNG QUÁT**:
**Nguyên tắc**: Đồng bộ mapping giữa tất cả hệ thống xử lý cùng dữ liệu
**Kỹ thuật**: Thêm punctuation keys vào common keys và mapping tương ứng
**Triển khai**:
```csharp
// Trong IsCommonKey() - thêm punctuation keys
0xBE => true, // Period (.)
0xBC => true, // Comma (,)

// Trong GetKeyName() - mapping tương ứng
0xBE => ".", // Period
0xBC => ",", // Comma
```

### **🔄 ÁP DỤNG RỘNG**:
**Lĩnh vực**: UI input validation, API data transformation, Database schema mapping
**Tình huống**: Khi có nhiều layer xử lý cùng dữ liệu với logic khác nhau
**Điều chỉnh**: Tạo shared mapping constants hoặc centralized mapping service

---

## 28/08/2025 - Hệ thống nhận diện và hiển thị phím tắt toàn diện

**🔍 VẤN ĐỀ**: Hệ thống phím tắt phức tạp với nhiều loại phím, nhiều cách nhận diện, hiển thị không nhất quán.

**💡 BẢN CHẤT VẤN ĐỀ**:

### **🎹 PHÂN LOẠI PHÍM**:
1. **Phím thông dụng**: A-Z, 0-9, F1-F12, Space, Enter, Shift, Ctrl, Alt
   - WPF tự động nhận diện qua `Key` enum
   - Hiển thị dễ dàng với `GetKeyDisplayNameSimple()`

2. **Phím đặc biệt VK**: Fn (VK_255), numpad (VK_96-VK_111), multimedia
   - WPF KHÔNG nhận diện được
   - Cần LOW_LEVEL_HOOK để detect
   - Cần logic riêng để hiển thị tên

3. **Phím UI**: Enter, Delete, Backspace trong dialog
   - Có chức năng UI (OK, Clear)
   - KHÔNG nên nhập làm shortcut
   - Cần xử lý đặc biệt

### **🔍 CÁC CÁCH NHẬN DIỆN**:
1. **WPF KeyDown**: Phím thông dụng, tự động, dễ dùng
2. **LOW_LEVEL_HOOK**: Phím đặc biệt, phức tạp, toàn cục
3. **VK SCAN**: Bridge từ LOW_LEVEL_HOOK vào dialog

### **🎯 VẤN ĐỀ KẾT HỢP**:
- **2 đường xử lý riêng biệt**: WPF KeyDown vs VK SCAN
- **2 logic hiển thị riêng**: `GetKeyDisplayNameSimple()` vs `GetEnhancedVKDisplayName()`
- **Không đồng bộ**: Logic numpad chỉ có ở 1 chỗ
- **Xung đột UI**: Phím UI vừa có chức năng vừa có thể nhập shortcut

**✅ GIẢI PHÁP TOÀN DIỆN**:

### **1. THỐNG NHẤT LOGIC HIỂN THỊ**:
```csharp
// Cả 2 method đều phải có logic numpad
GetKeyDisplayNameSimple() // Cho WPF KeyDown
GetEnhancedVKDisplayName() // Cho VK SCAN

// Numpad mapping: VK_96-VK_105 → Num0-Num9
>= 0x60 and <= 0x69 => $"Num{vk - 0x60}"
```

### **2. XỬ LÝ PHÍM UI ĐẶC BIỆT**:
```csharp
// Tách biệt chức năng UI và nhập shortcut
if (e.Key == Key.Enter) {
    if (OkButton.IsEnabled) OkButton_Click();
    return; // KHÔNG nhập shortcut
}
if (e.Key == Key.Delete || e.Key == Key.Back) {
    ClearShortcut();
    return; // KHÔNG nhập shortcut
}
```

### **3. BRIDGE PHÍM ĐẶC BIỆT**:
```csharp
// LOW_LEVEL_HOOK → VK SCAN → Dialog
// Fn (VK_255) cần bridge vì VK SCAN không detect
```

**🎯 BÀI HỌC QUAN TRỌNG**:
1. **Phím có 3 loại**: thông dụng, đặc biệt VK, UI - mỗi loại xử lý khác nhau
2. **2 đường nhận diện**: WPF vs LOW_LEVEL_HOOK - phải đồng bộ logic hiển thị
3. **Phím UI đặc biệt**: Tách biệt chức năng UI và nhập shortcut
4. **VK codes chuẩn**: VK_96-VK_105 = Numpad 0-9, VK_255 = Fn

**🔄 KHI NÀO DÙNG**: Mọi hệ thống phím tắt phức tạp có phím đặc biệt và dialog nhập.

---
