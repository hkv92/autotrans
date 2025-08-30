# KINH NGHIỆM LẬP TRÌNH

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
