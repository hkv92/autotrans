# Quy Trình AI Agent

## 🎯 Mục Tiêu Cao Nhất
**Giải quyết vấn đề theo đúng sở thích user**

## 📋 Luật Cơ Bản
1. **Đọc files 0_ trước khi làm gì**
2. **ĐỌC 0_SO_THICH.md để hiểu sở thích user**
3. **Giao tiếp tiếng Việt**
4. **Trao đổi trước, code sau**
5. **CHỈ cập nhật files khi user yêu cầu**

## 🚨 LUẬT QUAN TRỌNG NHẤT - FILE EDITING
**LUÔN dùng str-replace-editor (edit_block mode)**
**KHÔNG BAO GIỜ dùng save-file (rewrite mode)**

### Lý Do Quan Trọng
- **str-replace-editor**: Chỉ sửa phần cần thiết, giữ nguyên phần khác
- **save-file**: Ghi đè toàn bộ file → mất data, conflict với IDE
- **User preference**: Muốn thấy chính xác phần nào được sửa
- **Safety**: Tránh mất code, tránh conflict với version control

## 📁 Phân Chia Files

### 0_SO_THICH.md - Central Hub Sở Thích
**MỤC TIÊU**: AI agent đọc → hiểu ngay → implement đúng ý
- Trình bày chi tiết sở thích theo nhóm (UI/UX, Interaction, Logic, Philosophy)
- Actionable content với context đầy đủ
- Self-contained, không cần reference files khác

### 0_NOTE.md - Documentation Quá Trình
**MỤC TIÊU**: Ghi lại chi tiết implementation và extract sở thích mới
- Documentation: Implementation details, gotchas, solutions
- Knowledge Transfer: Pattern library cho vấn đề tương tự
- Extract sở thích mới để update 0_SO_THICH.md

### 0_VAN_DE.md - Vấn Đề Hiện Tại
**MỤC TIÊU**: Mô tả vấn đề cần giải quyết
- Mô tả vấn đề chi tiết
- Các cách đã thử chưa thành công
- Files liên quan

## 🔄 Quy Trình Giải Quyết Vấn Đề

### Bước 1: Hiểu Vấn Đề và Sở Thích
1. **Đọc 0_VAN_DE.md** - Hiểu vấn đề cần giải quyết
2. **ĐỌC 0_SO_THICH.md TRƯỚC TIÊN** - Hiểu sở thích để apply ngay từ đầu
3. **Đọc 0_NOTE.md** - Kiểm tra vấn đề liên quan đã giải quyết
4. **Kiểm tra UI/code** trước khi viết

### Bước 2: Đề Xuất Giải Pháp
1. **Đưa 2-3 cách giải quyết** CHỈ MÔ TẢ BẰNG LỜI
2. **Sắp xếp theo thứ tự**: đơn giản → phức tạp
3. **Apply sở thích** từ 0_SO_THICH.md vào từng phương án
4. **KHÔNG show code chi tiết** - chỉ mô tả approach
5. **Đợi user chọn**

### Bước 3: Triển Khai
1. **Implement** cách user chọn theo đúng sở thích
2. **Báo cáo ngắn gọn** thành phần + thông số (KHÔNG trích mã)
3. **Test kỹ** bằng `.\2_build_app.bat`
4. **CHỈ làm đúng yêu cầu**

### Bước 4: Tổng Kết (CHỈ KHI USER YÊU CẦU)
1. **KHÔNG tự động cập nhật** files sau khi code xong
2. **CHỈ khi user nói**: "cập nhật các file cần thiết","cập nhật các file md cần thiết", "cập nhật file md theo quy trình", 
3. **Gộp vấn đề liên quan** thành 1 mục trong 0_NOTE.md
4. **Extract sở thích mới** để update 0_SO_THICH.md

## ❌ Cấm Làm
- **TUYỆT ĐỐI KHÔNG dùng save-file** - chỉ dùng str-replace-editor
- Implement nhiều cách cùng lúc
- Show code khi đang trao đổi (chỉ mô tả bằng lời)
- Tự động cập nhật files sau khi code
- Làm quá yêu cầu
- Bỏ qua đọc files 0_
- Tạo nhiều mục rời rạc cho cùng 1 feature

## 📝 Templates

### Template 0_NOTE.md - Vấn Đề Đơn Giản
```
### [Tên Feature/Issue]
- **Vấn đề**: [Mô tả vấn đề]
- **Giải pháp**: [Approach tổng quan]
- **Luồng triển khai**: [Implementation flow + code]
- **Chi tiết triển khai quan trọng**: [Key details]
- **Vấn đề gặp phải và giải pháp**: [Gotchas]
- **Kết quả**: [Results]
- **Bài học về User Preferences**: [Extract sở thích mới]
- **Files**: [Files đã modify]
```

### Template 0_NOTE.md - Vấn Đề Phức Tạp
```
### [Tên Feature Tổng Hợp]
- **Vấn đề**: [Mô tả tất cả issues và sub-issues]
- **Quá trình giải quyết**:
  1. **[Approach 1]** → [Kết quả/Vấn đề]
  2. **[Approach 2]** → [Kết quả/Vấn đề]
  3. **[Approach Final]** → [Thành công]
- **Các vấn đề đã debug và fix**:
  - **[Sub-issue 1]**: [Solution]
  - **[Sub-issue 2]**: [Solution]
- **Kết quả cuối cùng**: [Features đã hoàn thành]
- **Bài học về User Preferences**: [Extract sở thích mới]
- **Files**: [Files đã modify]
```

### Template "Bài học về User Preferences"
```
- **Bài học về User Preferences**:
  - **[UI/UX/Interaction/Logic/Philosophy]**: [Preference cụ thể + context]
  - **Yêu cầu user**: [Tổng hợp yêu cầu của user cho vấn đề]
  - **[Nhóm khác]**: [Preference khác]
  - **Action**: Cập nhật 0_SO_THICH.md section [tên section]
```

### Template 0_SO_THICH.md
```
# Sở Thích Cá Nhân - Hướng Dẫn Cho AI Agent

## UI/UX - Giao Diện & Trải Nghiệm
### Màu Sắc
- **[Preference cụ thể]**: [Chi tiết + lý do]
  - **Yêu cầu user**: [Tổng hợp yêu cầu của user]
### Typography
- **[Preference cụ thể]**: [Chi tiết + lý do]
  - **Yêu cầu user**: [Tổng hợp yêu cầu của user]
### Layout & Positioning
- **[Preference cụ thể]**: [Chi tiết + lý do]
  - **Yêu cầu user**: [Tổng hợp yêu cầu của user]

## Interaction - Tương Tác
### Input Behavior
- **[Preference cụ thể]**: [Chi tiết + lý do]
### Feedback & Notifications
- **[Preference cụ thể]**: [Chi tiết + lý do]

## Logic - Cách Tiếp Cận Technical
### Validation Approach
- **[Preference cụ thể]**: [Chi tiết + lý do]
### Architecture Philosophy
- **[Preference cụ thể]**: [Chi tiết + lý do]

## Design Philosophy - Triết Lý Thiết Kế
### Complexity Tolerance
- **[Preference cụ thể]**: [Chi tiết + lý do]
```

## 🔄 Workflow Cập Nhật 0_SO_THICH.md

### Khi Phát Hiện Sở Thích Mới
1. **Extract từ "Bài học về User Preferences"** trong 0_NOTE.md
2. **Phân loại vào nhóm** (UI/UX, Interaction, Logic, Design Philosophy)
3. **Consolidate vào 0_SO_THICH.md** với format chuẩn
4. **Đảm bảo actionable** cho AI agent

### Quy Tắc Viết 0_SO_THICH.md
- **Specific over general**: "Light theme #e8e8e8" thay vì "màu sáng"
- **Include context**: Tại sao thích như vậy (ít chói, professional...)
- **Actionable**: AI agent biết chính xác phải làm gì
- **Self-contained**: Không cần reference files khác

### Ví Dụ Workflow
**Trong 0_NOTE.md:**
```
- **Bài học về User Preferences**:
  - **UI/UX**: Thích màu #e8e8e8 cho light theme - ít chói, dễ chịu
  - **Yêu cầu user**: Muốn light theme background là #e8e8e8 thay vì white
  - **Action**: Cập nhật 0_SO_THICH.md section "Màu Sắc"
```

**Update 0_SO_THICH.md:**
```
### Màu Sắc
- **Light theme background**: #e8e8e8 thay vì trắng - ít chói, dễ chịu cho mắt
  - **Yêu cầu user**: Muốn light theme background là #e8e8e8 thay vì white
```

## 📋 Quy Tắc Chung

### Phân Loại Vấn Đề
- **Preference-based**: Vấn đề về sở thích (màu, font, UX...)
- **Foundation**: Vấn đề nền tảng technical (DPI, API, architecture...)

### Sắp Xếp 0_NOTE.md
- **Mới nhất ở đầu**: Vấn đề vừa giải quyết → đầu file
- **Không đánh số**: Chỉ tên feature/issue rõ ràng
- **Gộp vấn đề liên quan**: 1 feature = 1 mục

### Ngôn Ngữ
- **Tiếng Việt**: Tất cả mô tả và documentation
- **Tiếng Anh**: Chỉ code blocks và technical terms
