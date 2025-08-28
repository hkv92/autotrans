# KINH NGHIỆM LẬP TRÌNH

> **Ghi chú**: Kinh nghiệm mới nhất ở trên cùng. Mỗi kinh nghiệm cách nhau bằng dấu `---`.

---

## [2025-08-28] - Hiển thị VK_255 (phím Fn) trong ShortcutCaptureDialog

**🔍 VẤN ĐỀ**: Phím Fn (VK_255) được detect nhưng không hiển thị trong dialog capture shortcut.

**💡 NGUYÊN NHÂN**: VK_255 được detect bởi Enhanced VK Scanning trong ShortcutService nhưng không được chuyển đến ShortcutCaptureDialog qua KeyboardDebugMessage event.

**✅ GIẢI PHÁP**: 
1. Sửa `ShortcutService.OnKeyEvent()` - thêm fire KeyboardDebugMessage cho VK_255
2. Sửa `ShortcutCaptureDialog.OnEnhancedVKDetected()` - xử lý VK_255 từ event
3. Sửa `GetKeyDisplayNameSimple()` - thêm case đặc biệt cho VK_255

**🎯 BÀI HỌC**: Enhanced VK Scanning cần fire event để dialog nhận được, không chỉ log.

**🔄 KHI NÀO DÙNG**: Khi cần hiển thị phím đặc biệt (VK_255, VK_231...) trong dialog capture.

---

## [2025-08-28] - Tính năng vô hiệu hóa dịch khi dialog bật đã hoạt động

**🔍 VẤN ĐỀ**: Cần vô hiệu hóa translation khi ShortcutCaptureDialog mở để tránh dịch khi nhập phím tắt.

**💡 NGUYÊN NHÂN**: Đã có sẵn cơ chế pause/resume shortcut matching trong ShortcutService.

**✅ GIẢI PHÁP**: Không cần sửa gì - tính năng đã hoạt động:
- Dialog mở → `PauseShortcutMatchingAsync()` → `_isShortcutMatchingPaused = true`
- `CheckShortcutMatch()` skip khi paused → không fire ShortcutPressed event
- Dialog đóng → `ResumeShortcutMatchingAsync()` → resume bình thường

**🎯 BÀI HỌC**: Kiểm tra kỹ tính năng hiện có trước khi code thêm. Đôi khi đã có sẵn.

**🔄 KHI NÀO DÙNG**: Khi cần pause/resume bất kỳ tính năng nào trong lúc capture input.

---

