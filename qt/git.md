# QUY TRÌNH GIT - QUẢN LÝ MÃ NGUỒN

## 🎯 MỤC TIÊU
Hướng dẫn các thao tác Git cơ bản và nâng cao cho dự án autoTrans, bao gồm quy trình ép push để đảm bảo không bỏ sót file.

## 🔍 KHI NÀO DÙNG QUY TRÌNH NÀY
- Khi cần thực hiện các thao tác Git: commit, push, pull
- Khi muốn sao lưu code trước thay đổi lớn
- Khi gặp conflict hoặc cần khôi phục code
- Khi cần **ép push** để đảm bảo không bỏ sót file nào

## 📋 CÁC THAO TÁC GIT CƠ BẢN

### 🔍 Kiểm tra và xem thông tin
- **Kiểm tra trạng thái**: `git status` - xem file nào đã thay đổi, cần add hay commit
- **Xem lịch sử**: `git log --oneline` - xem commit history ngắn gọn
- **Xem thay đổi**: `git diff` - xem chi tiết những gì đã thay đổi trong file

### ➕ Thêm và lưu thay đổi
- **Thêm tất cả file**: `git add .` - thêm tất cả file đã thay đổi vào staging
- **Thêm file cụ thể**: `git add <tên_file>` - chỉ thêm file cụ thể
- **Commit**: `git commit -m "mô tả thay đổi"` - lưu thay đổi với message mô tả

### 🔄 Đồng bộ với remote repository
- **Push**: `git push` - đẩy commit lên remote repository
- **Pull**: `git pull` - kéo code mới từ remote về local
- **Clone**: `git clone <url>` - sao chép repository từ remote

## 🚀 QUY TRÌNH ÉP PUSH - ĐẢM BẢO KHÔNG BỎ SÓT FILE

### 🎯 Khi nào dùng ép push?
- Khi muốn đảm bảo **tất cả file** được đồng bộ lên Git
- Khi nghi ngờ có file bị bỏ sót trong các lần commit trước
- Khi cần **ép buộc** add và push tất cả thay đổi

### 📋 Các bước thực hiện ép push

#### Bước 1: Ép Add (Bắt buộc thêm tất cả)
```bash
git add . --force
```
- Thêm **tất cả file** kể cả những file có thể bị bỏ qua
- Hiển thị warning về line ending (LF/CRLF) - đây là bình thường
- Đảm bảo không file nào bị bỏ sót

#### Bước 2: Ép Commit (Bắt buộc lưu thay đổi)
```bash
git commit -m "Ép commit toàn bộ dự án - đảm bảo không bỏ sót"
```
- Commit **tất cả thay đổi** đã được add
- Sử dụng message rõ ràng để dễ theo dõi
- Nếu không có gì thay đổi sẽ báo "nothing to commit"

#### Bước 3: Ép Push (Bắt buộc đẩy lên remote)
```bash
git push --force
```
- **Ép buộc** push lên remote repository
- Ghi đè lên remote nếu có conflict
- **Cẩn thận**: chỉ dùng khi chắc chắn

#### Bước 4: Kiểm tra kết quả
```bash
git status
```
- Xác nhận working tree clean
- Đảm bảo "nothing to commit, working tree clean"
- Xác nhận "Your branch is up to date with 'origin/main'"

### ⚠️ Lưu ý quan trọng về ép push
- **Chỉ dùng khi cần thiết** - không phải thao tác hàng ngày
- **Có thể ghi đè** lịch sử Git nếu dùng `--force`
- **Kiểm tra kỹ** trước khi thực hiện
- **Backup** code quan trọng trước khi ép push

## 🔧 QUY TRÌNH COMMIT CHUẨN HÀNG NGÀY

### Bước 1: Chuẩn bị
- Kiểm tra code không có lỗi syntax
- Test cơ bản để đảm bảo ứng dụng chạy được
- Xem lại những thay đổi đã làm

### Bước 2: Kiểm tra trạng thái
```bash
git status
```
- Xem file nào đã thay đổi
- Xác định file nào cần commit

### Bước 3: Thêm file cần commit
```bash
git add .                    # Thêm tất cả file
# hoặc
git add <file_cụ_thể>       # Thêm file cụ thể
```

### Bước 4: Xem lại thay đổi (tùy chọn)
```bash
git diff --staged
```
- Xem chi tiết những gì sẽ được commit
- Đảm bảo không commit nhầm

### Bước 5: Commit với message rõ ràng
```bash
git commit -m "mô tả ngắn gọn về thay đổi"
```

### Bước 6: Push lên remote
```bash
git push
```

## 📝 QUY TẮC VIẾT COMMIT MESSAGE

### Các loại commit phổ biến:

| **Loại thay đổi** | **Prefix** | **Ví dụ** |
|-------------------|------------|-----------|
| Tính năng mới | `feat:` | `feat: thêm shortcut Ctrl+Shift+T` |
| Sửa lỗi | `fix:` | `fix: sửa lỗi crash khi dịch` |
| Tài liệu | `docs:` | `docs: cập nhật hướng dẫn cài đặt` |
| Tái cấu trúc | `refactor:` | `refactor: tối ưu TranslationService` |
| Test | `test:` | `test: thêm unit test cho clipboard` |
| Bảo trì | `chore:` | `chore: cập nhật dependencies` |

### Nguyên tắc viết message:
- **Ngắn gọn**: dưới 50 ký tự cho dòng đầu
- **Rõ ràng**: mô tả chính xác thay đổi gì
- **Tiếng Việt**: dễ hiểu cho team Việt Nam
- **Động từ**: bắt đầu bằng động từ (thêm, sửa, cập nhật...)

## ⚠️ LƯU Ý QUAN TRỌNG

### File .gitignore đã cấu hình
Dự án đã thiết lập .gitignore để loại trừ:
- **File build**: `bin/`, `obj/`, `*.exe`, `*.pdb`
- **File tạm**: `*.cache`, `*.log`, `*.tmp`
- **File IDE**: `*.user`, `*.suo`, `.vs/`
- **File lớn**: `lid.176.bin`, model files

### Trước khi commit - checklist:
- ✅ **Code không lỗi** - build thành công
- ✅ **Test cơ bản** - ứng dụng chạy được
- ✅ **Xem lại thay đổi** - dùng `git diff`
- ✅ **Message rõ ràng** - mô tả chính xác
- ✅ **Không commit file thừa** - kiểm tra `git status`

### Khi gặp merge conflict:
1. **Xem file conflict**: `git status` - file nào bị conflict
2. **Mở file sửa**: tìm và sửa các dấu `<<<<<<<`, `=======`, `>>>>>>>`
3. **Test lại**: đảm bảo code vẫn chạy sau khi sửa
4. **Add và commit**: `git add .` rồi `git commit`

## 🚨 TÌNH HUỐNG KHẨN CẤP

### Commit nhầm - muốn hoàn tác:
```bash
git reset --soft HEAD~1    # Hoàn tác commit, giữ thay đổi trong staging
git reset --hard HEAD~1    # Hoàn tác commit, xóa luôn thay đổi (nguy hiểm!)
```

### Push nhầm - muốn hoàn tác:
```bash
git revert <commit_hash>   # Tạo commit mới để hoàn tác commit cũ (an toàn)
```

### Mất code - muốn khôi phục:
```bash
git reflog                 # Xem lịch sử tất cả thao tác Git
git checkout <commit>      # Khôi phục về commit cụ thể
git branch backup-<date>   # Tạo branch backup trước khi làm gì
```

### Repository bị lỗi:
```bash
git fsck                   # Kiểm tra tính toàn vẹn repository
git gc                     # Dọn dẹp và tối ưu repository
```

## 📋 CÁC THAO TÁC GIT NÂNG CAO

### 🔧 Quản lý thay đổi
- **Hoàn tác file**: `git checkout -- <file>` - hoàn tác thay đổi chưa commit
- **Reset commit**: `git reset --soft HEAD~1` - hoàn tác commit cuối nhưng giữ thay đổi
- **Stash**: `git stash` - lưu tạm thay đổi để làm việc khác
- **Apply stash**: `git stash pop` - khôi phục thay đổi đã stash

### 🌿 Quản lý branch
- **Tạo branch**: `git checkout -b <tên_branch>` - tạo và chuyển sang branch mới
- **Chuyển branch**: `git checkout <tên_branch>` - chuyển sang branch khác
- **Merge branch**: `git merge <tên_branch>` - gộp branch vào branch hiện tại
- **Xóa branch**: `git branch -d <tên_branch>` - xóa branch đã merge

### 🔍 Xem thông tin chi tiết
- **Xem remote**: `git remote -v` - xem URL của remote repositories
- **Xem branch**: `git branch -a` - liệt kê tất cả branches
- **Xem file thay đổi**: `git diff --name-only` - chỉ xem tên file thay đổi

## 🎯 KẾT LUẬN

Quy trình Git này giúp:
- **Quản lý code** một cách có hệ thống
- **Đồng bộ** với team hiệu quả
- **Ép push** khi cần đảm bảo không bỏ sót file
- **Xử lý tình huống khẩn cấp** khi gặp sự cố

### Các điểm quan trọng cần nhớ:
1. **Luôn kiểm tra** `git status` trước khi làm gì
2. **Commit thường xuyên** với message rõ ràng
3. **Dùng ép push** khi cần đảm bảo đồng bộ hoàn toàn
4. **Backup trước** khi thực hiện thay đổi lớn
5. **Test code** trước khi commit và push

Hãy tuân thủ quy trình để dự án luôn ổn định và dễ bảo trì!


