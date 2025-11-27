# 🧪 TESTING VK CAPTURE - USER GUIDE

**Status:** ✅ Build successful, App running  
**Date:** 2025-11-27  
**Ready for:** User testing  

---

## 📋 WHAT WAS IMPLEMENTED

### ✅ Backend (Rust)
- VK Capture service với willhook (low-level keyboard hook)
- Capture tất cả VK codes (0-255) including media keys
- Format "Phím XXX" giống hệt 11old
- Event polling thread để emit realtime events

### ✅ Frontend (TypeScript)
- Auto-start VK capture khi vào edit mode
- Listen và hiển thị VK codes captured
- Visual indicator: 🟢 VK Capture Active
- Readable name hiển thị: "(Volume Mute)"

---

## 🚀 APP ĐÃ CHẠY

App đang chạy trong PowerShell window mới với `pnpm run dev`.

**Verify app started:**
1. Kiểm tra PowerShell window hiện logs
2. Tìm dòng log: `✅ VK capture service initialized (hook inactive)`
3. App window sẽ mở tự động

---

## 🧪 CÁCH TEST VK CAPTURE

### Test Case 1: Media Keys (QUAN TRỌNG NHẤT)

**Mục tiêu:** Verify media keys được capture thành công

**Steps:**
1. Mở app → Click vào Settings (hoặc hotkey settings area)
2. Tìm input field cho hotkey (Win32 mode)
3. Click button **"Edit"** (icon bút chì)
4. Quan sát xuất hiện:
   ```
   🟢 VK Capture Active
   ```
5. **Nhấn một media key** (ví dụ: Volume Mute, Volume Up/Down)
6. **Expected result:**
   ```
   Input field hiển thị: "Phím 173"
   Dưới input: "(Volume Mute)" hoặc tên key tương ứng
   ```
7. Click button **"Save"** (icon checkmark)
8. Verify hotkey được lưu là "Phím 173"

**Media keys để test:**
- **Volume Mute** → Phím 173
- **Volume Down** → Phím 174
- **Volume Up** → Phím 175
- **Media Next** → Phím 176
- **Media Prev** → Phím 177
- **Media Stop** → Phím 178
- **Media Play/Pause** → Phím 179

### Test Case 2: Common Keys (Backward Compatibility)

**Mục tiêu:** Verify common keys vẫn hoạt động

**Steps:**
1. Click "Edit" button
2. Nhấn **F5** key
3. **Expected:** Hiển thị "F5" hoặc "Phím 116"
4. Nhấn **Ctrl+T**
5. **Expected:** Hiển thị "Ctrl+T"

### Test Case 3: Special Keys (Nếu có)

**Mục tiêu:** Test các VK code đặc biệt

**Steps:**
1. Click "Edit" button
2. Nhấn **Fn key** (nếu keyboard có)
3. **Expected:** Hiển thị "Phím 255" (nếu keyboard support)

### Test Case 4: Integration End-to-End

**Mục tiêu:** Verify toàn bộ workflow hoạt động

**Steps:**
1. Capture media key "Phím 173" (Volume Mute)
2. Save hotkey
3. Exit edit mode
4. Test trigger hotkey → Nhấn Volume Mute
5. **Expected:** Workflow được trigger (translation hoặc action được thực hiện)

---

## 🔍 LOGS ĐỂ CHECK

### Khi khởi động app (trong PowerShell):
```
🪟 Windows detected - Initializing Win32 services
✅ Win32 hotkey service initialized and ready
✅ VK capture service initialized (hook inactive)
   Low-level keyboard hook for media/special keys
```

### Khi click "Edit" button:
```
🔑 VK_CAPTURE: Starting keyboard hook...
🔑 VK_CAPTURE: Event polling thread started
✅ VK_CAPTURE: Hook started successfully
```

### Khi nhấn media key:
```
🔑 VK_CAPTURE: Key pressed - VK_AD (173)
🔑 VK_CAPTURE: Captured 'Phím 173' (Volume Mute)
```

### Khi click "Save" hoặc "Cancel":
```
🔑 VK_CAPTURE: Stopping keyboard hook...
🔑 VK_CAPTURE: Event polling thread stopped
✅ VK_CAPTURE: Hook stopped successfully
```

---

## ❌ TROUBLESHOOTING

### Problem 1: Không thấy "VK Capture Active"
**Possible causes:**
- Frontend không gọi được `start_vk_capture` command
- Check browser console (F12) for errors

**Solution:**
- Check logs trong PowerShell
- Verify Tauri commands registered: `commands::vk_capture::start_vk_capture`

### Problem 2: Media keys không captured
**Possible causes:**
- Keyboard không gửi VK code (rare)
- OS hoặc driver consume event trước app

**Solution:**
- Test với keyboard khác
- Check logs xem có event nào được receive không
- Một số laptop keyboard cần Fn key combination

### Problem 3: Hook không stop khi cancel
**Possible causes:**
- Event listener không cleanup
- Thread vẫn chạy

**Solution:**
- Restart app
- Check logs: "Event polling thread stopped" phải xuất hiện

### Problem 4: App crash khi capture
**Possible causes:**
- willhook hook error
- Thread panic

**Solution:**
- Check logs trong PowerShell
- Restart app và test lại

---

## 📊 COMPARISON: BEFORE vs AFTER

| Feature | TRƯỚC (11old) | SAU (new - VK Capture) |
|---------|---------------|------------------------|
| Media keys (VK 173-183) | ✅ Capture được | ✅ **Capture được** |
| Format | "Phím XXX" | ✅ **"Phím XXX"** (match 100%) |
| UX | Dialog popup | ✅ **Inline edit với indicator** |
| Backend support | ✅ Parse sẵn | ✅ **Parse + Capture** |
| Thread-safe | ✅ | ✅ **Arc<Mutex<>>** |
| Cleanup | Manual | ✅ **Auto cleanup on Drop** |

---

## ✅ SUCCESS CRITERIA

Để implementation được coi là thành công:

### Must Have (Minimum)
- [ ] Media key VK 173 (Volume Mute) capture được
- [ ] Hiển thị "Phím 173" trong input
- [ ] Click Save lưu được hotkey
- [ ] Backend parse được "Phím 173"
- [ ] Hook cleanup sau khi save/cancel (check logs)

### Nice to Have (Bonus)
- [ ] Tất cả media keys (VK 173-183) capture được
- [ ] Readable name hiển thị đúng
- [ ] Common keys (F5, Ctrl+T) vẫn hoạt động
- [ ] End-to-end: Trigger hotkey → Workflow chạy

---

## 🐛 BUG REPORTING

Nếu gặp issue, báo cáo với format:

```markdown
### Issue: [Mô tả ngắn gọn]

**Steps to reproduce:**
1. ...
2. ...

**Expected result:**
...

**Actual result:**
...

**Logs from PowerShell:**
```
[paste logs here]
```

**Screenshots/Video:**
[if applicable]
```

---

## 📝 NEXT STEPS AFTER TESTING

### If Testing PASSED ✅
1. Document kết quả test
2. Commit code với message format RULES.md
3. Optional: Thêm enhancements (dropdown common keys, etc.)

### If Testing FAILED ❌
1. Copy logs từ PowerShell
2. Screenshot lỗi (nếu có)
3. Report issue theo format trên
4. Tôi sẽ debug và fix

---

## 🎯 TEST CHECKLIST

Copy checklist này và tick ✅ khi test:

```
BASIC FUNCTIONALITY:
[ ] App khởi động OK
[ ] Logs hiển thị "VK capture service initialized"
[ ] Click Edit → Thấy "🟢 VK Capture Active"
[ ] Click Cancel → Indicator biến mất

MEDIA KEYS CAPTURE:
[ ] Volume Mute (VK 173) → Phím 173 ✅
[ ] Volume Down (VK 174) → Phím 174 ✅
[ ] Volume Up (VK 175) → Phím 175 ✅
[ ] At least 1 media key works ✅

SAVE & INTEGRATION:
[ ] Save hotkey "Phím 173" thành công
[ ] Hotkey xuất hiện trong settings
[ ] Logs show "Hook stopped successfully"

END-TO-END WORKFLOW:
[ ] Trigger hotkey (nhấn media key)
[ ] Workflow execute (translation hoặc action)
[ ] No errors in logs

EDGE CASES:
[ ] Click Edit → Cancel → No memory leak (check logs)
[ ] Click Edit → Click Edit again → Không duplicate hooks
[ ] Close app → Hook cleanup OK (logs confirm)
```

---

## 💬 FEEDBACK

Sau khi test xong, feedback:
- ✅ **PASS:** "VK capture hoạt động tốt, media keys captured successfully"
- ⚠️ **PARTIAL:** "Common keys OK nhưng media key X không capture được"
- ❌ **FAIL:** "Hook không start hoặc app crash" (kèm logs)

---

**Document Version:** 1.0  
**Last Updated:** 2025-11-27  
**Status:** Ready for Testing ✅
