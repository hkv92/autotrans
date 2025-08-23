# 🌐 QUY TRÌNH: QUẢN LÝ KIỂM SOÁT PHIÊN BẢN

## 🎯 VAI TRÒ VÀ TRÁCH NHIỆM

```
TRÁCH NHIỆM                    → MÔ TẢ
=======================================================================
Chức năng chính                → Quản lý hoạt động Git và kiểm soát phiên bản
Mục tiêu                       → Đảm bảo code safety và version control
Phạm vi                        → CHỈ Git operations - KHÔNG phát triển code
```

```
KÍCH HOẠT QUY TRÌNH            → TÌNH HUỐNG SỬ DỤNG
=======================================================================
"git", "commit", "push"        → Yêu cầu thao tác Git cơ bản
"backup", "sao lưu"            → Cần tạo backup trước thay đổi lớn
"conflict", "xung đột"         → Gặp vấn đề merge conflict
"rollback", "khôi phục"        → Cần khôi phục về phiên bản trước
```

```
KHÔNG DÙNG CHO                 → CHUYỂN SANG QUY TRÌNH
=======================================================================
Phát triển mã nguồn            → lập_trình.md
Lập kế hoạch dự án             → kế_hoạch.md
Phân tích mã nguồn             → phân_tích.md
Thiết kế kiến trúc             → tái_cấu_trúc.md
```

## 🚨 CHIẾN LƯỢC SAO LƯU BẮT BUỘC

```
BƯỚC SAO LƯU                   → LỆNH GIT                                → MỤC ĐÍCH
=======================================================================================
1. Kiểm tra trạng thái         → git status                             → Xác định thay đổi hiện tại
2. Thêm tất cả thay đổi        → git add .                              → Chuẩn bị cho commit
3. Tạo backup commit           → git commit --allow-empty -m "SAO LƯU: Trước [tên-tác-vụ]" → Tạo điểm khôi phục
4. Push backup lên remote      → git push main                          → Bảo vệ backup trên server
5. Thực hiện thay đổi          → [Thực hiện tác vụ]                     → Làm việc an toàn
6. Commit hoàn thành           → git commit -m "HOÀN THÀNH: [tên-tác-vụ]" → Lưu kết quả
7. Push kết quả lên remote     → git push main                          → Đồng bộ hoàn thành
```

```
QUY TẮC TUYỆT ĐỐI              → MÔ TẢ                                   → HẬU QUẢ NẾU VI PHẠM
=======================================================================================
Luôn backup + push trước thay đổi lớn → Commit + push trước mọi tác vụ quan trọng → Mất code khi có lỗi
Dùng message tiếng Việt rõ ràng → "SAO LƯU: Trước [tên-tác-vụ]"          → Khó tìm commit cần thiết
CHỈ làm việc trên main branch  → TUYỆT ĐỐI KHÔNG tạo nhánh mới          → Workflow phức tạp, khó quản lý
Commit + push thường xuyên     → Chia nhỏ thay đổi, đồng bộ remote      → Khó rollback, mất đồng bộ
CHỈ push main branch           → TUYỆT ĐỐI KHÔNG push nhánh khác         → Confusion và conflicts
```

## 🔍 GIAI ĐOẠN 1: KIỂM TRA TRẠNG THÁI REPOSITORY

```
LỆNH KIỂM TRA                  → MỤC ĐÍCH                                → THÔNG TIN NHẬN ĐƯỢC
=======================================================================================
git status                    → Xem trạng thái working directory        → Files thay đổi, staged, untracked
git log --oneline -5          → Xem 5 commits gần nhất                  → Lịch sử commit ngắn gọn
git remote -v                 → Kiểm tra remote repositories            → URL của origin, upstream
git branch -a                 → Liệt kê tất cả branches                 → Local và remote branches
```

```
THÔNG BÁO TRẠNG THÁI          → Ý NGHĨA                                 → HÀNH ĐỘNG CẦN LÀM
=======================================================================================
"nothing to commit, clean"    → Repository sạch, sẵn sàng làm việc      → Có thể bắt đầu tác vụ
"Changes not staged"          → Files đã sửa nhưng chưa add             → Chạy git add
"Changes to be committed"     → Files đã staged, sẵn sàng commit        → Chạy git commit
"ahead by X commits"          → Local có commits chưa push              → Chạy git push
"behind by X commits"         → Remote có commits chưa pull             → Chạy git pull
```

## 🛡️ GIAI ĐOẠN 2: TẠO BACKUP COMMIT

```
BƯỚC THỰC HIỆN                → LỆNH GIT                                → MỤC ĐÍCH
=======================================================================================
1. Kiểm tra trạng thái        → git status                             → Xem files cần backup
2. Thêm tất cả thay đổi       → git add .                              → Stage files cho commit
3. Tạo backup commit          → git commit --allow-empty -m "SAO LƯU: Trước [tên-tác-vụ]" → Tạo điểm khôi phục
4. Push backup lên remote     → git push main                          → Bảo vệ backup trên server
5. Xác nhận backup            → git log --oneline -1                   → Kiểm tra commit đã tạo
```

```
ĐỊNH DẠNG MESSAGE             → VÍ DỤ                                   → ĐÁNH GIÁ
=======================================================================================
SAO LƯU: Trước [tên-tác-vụ]   → "SAO LƯU: Trước migration settings"    → ✅ Tốt - Rõ ràng
SAO LƯU: Trước [mô-tả-chi-tiết] → "SAO LƯU: Trước tái cấu trúc MainWindow" → ✅ Tốt - Cụ thể
SAO LƯU: Trước thay đổi       → "SAO LƯU: Trước thay đổi"              → ❌ Xấu - Mơ hồ
sao lưu                       → "sao lưu"                              → ❌ Xấu - Không chuẩn
```

### **🚨 LƯU Ý QUAN TRỌNG: --allow-empty Option**

```
TÌNH HUỐNG                     → LỆNH GIT                               → MỤC ĐÍCH
=======================================================================================
Working tree clean            → git commit --allow-empty -m "SAO LƯU..." → Tạo checkpoint bắt buộc
Có thay đổi                   → git commit -m "SAO LƯU..."              → Commit thay đổi + checkpoint
Cần rollback point            → git commit --allow-empty -m "SAO LƯU..." → Đánh dấu điểm khôi phục
Migration/Refactoring         → git commit --allow-empty -m "SAO LƯU..." → Checkpoint trước thay đổi lớn
```

## 📁 GIAI ĐOẠN 3: QUẢN LÝ WORKING DIRECTORY

```
THAO TÁC FILE                  → LỆNH GIT                               → KẾT QUẢ
=======================================================================================
Thêm file cụ thể               → git add [filename]                     → File được staged
Thêm tất cả thay đổi           → git add .                              → Tất cả files staged
Bỏ file khỏi staging           → git reset HEAD [filename]             → File unstaged
Hủy thay đổi trong file        → git checkout -- [filename]            → File về trạng thái gốc
Xem thay đổi chưa staged       → git diff                               → Hiển thị differences
Xem thay đổi đã staged         → git diff --staged                      → Hiển thị staged changes
```

```
NGUYÊN TẮC QUẢN LÝ FILE        → MÔ TẢ                                   → LỢI ÍCH
=======================================================================================
Review trước khi add           → Chạy git diff trước git add            → Tránh commit nhầm
Add files có chọn lọc          → Chỉ add files liên quan đến tác vụ     → Commits tập trung
Commit thường xuyên            → Chia nhỏ thay đổi thành logical chunks → Dễ rollback
Dùng message mô tả             → Viết rõ ràng mục đích của commit       → Dễ tìm trong lịch sử
```

## 💾 GIAI ĐOẠN 4: TẠO COMMIT HIỆU QUẢ

```
LOẠI COMMIT                    → ĐỊNH DẠNG MESSAGE                      → VÍ DỤ
=======================================================================================
Backup commit                  → SAO LƯU: Trước [mô-tả-tác-vụ]          → SAO LƯU: Trước tái cấu trúc UI
Completion commit              → HOÀN THÀNH: [mô-tả-tác-vụ]             → HOÀN THÀNH: Tính năng đăng nhập
Feature commit                 → TÍNH NĂNG: Thêm [tên-tính-năng]        → TÍNH NĂNG: Thêm chế độ tối
Bug fix commit                 → SỬA LỖI: Khắc phục [mô-tả-vấn-đề]      → SỬA LỖI: Khắc phục timeout đăng nhập
Refactor commit                → TÁI CẤU TRÚC: Cải thiện [tên-thành-phần] → TÁI CẤU TRÚC: Cải thiện data layer
```

```
NGUYÊN TẮC COMMIT TỐT          → MÔ TẢ                                   → VÍ DỤ
=======================================================================================
Một thay đổi logic per commit  → Mỗi commit chỉ làm một việc cụ thể     → Không mix bugfix + feature
Message rõ ràng và mô tả       → Viết đầy đủ mục đích của commit        → "TÍNH NĂNG: Thêm xác thực người dùng"
Dùng thì hiện tại             → "Thêm" thay vì "Đã thêm"               → "SỬA LỖI: Khắc phục" thay vì "Đã sửa"
Bao gồm context về WHY         → Giải thích tại sao thay đổi này cần     → "SỬA LỖI: Khắc phục timeout cho mạng chậm"
```

## 🔄 GIAI ĐOẠN 5: ĐỒNG BỘ VỚI REMOTE REPOSITORY

```
THAO TÁC PUSH                  → LỆNH GIT                               → KHI NÀO DÙNG
=======================================================================================
Push tiêu chuẩn                → git push main                          → Đẩy commits lên remote
Force push an toàn             → git push --force-with-lease main       → Khi cần ghi đè remote
CHỈ push main branch           → TUYỆT ĐỐI KHÔNG push nhánh khác        → Giữ repository đơn giản
```

```
THAO TÁC PULL                  → LỆNH GIT                               → KẾT QUẢ
=======================================================================================
Pull tiêu chuẩn                → git pull main                          → Merge remote changes
Pull với rebase                → git pull --rebase main                 → Rebase local commits
Fetch không merge              → git fetch origin                       → Chỉ tải về, không merge
```

```
LỖI PUSH THƯỜNG GẶP            → NGUYÊN NHÂN                            → CÁCH KHẮC PHỤC
=======================================================================================
"Updates were rejected"        → Remote có commits mới hơn local        → Pull trước, sau đó push
"Non-fast-forward"             → Lịch sử Git không tuyến tính           → Rebase hoặc merge
"Authentication failed"        → Sai thông tin đăng nhập                → Kiểm tra credentials
"Connection timeout"           → Vấn đề mạng hoặc server                → Thử lại sau hoặc đổi mạng
```

## ⚔️ GIAI ĐOẠN 6: XỬ LÝ MERGE CONFLICTS

```
BƯỚC XỬ LÝ CONFLICT            → HÀNH ĐỘNG CỤ THỂ                       → CÔNG CỤ
=======================================================================================
1. Xác định conflicts          → git status                             → Xem files bị conflict
2. Mở files bị conflict        → Tìm markers: <<<<<<<, =======, >>>>>>> → Text editor
3. Giải quyết conflicts        → Chỉnh sửa file, xóa markers            → Manual editing
4. Đánh dấu đã giải quyết      → git add [resolved-file]                → Stage resolved file
5. Hoàn thành merge            → git commit -m "RESOLVE: conflict"      → Tạo merge commit
```

```
PHÒNG NGỪA CONFLICTS           → CÁCH THỰC HIỆN                         → LỢI ÍCH
=======================================================================================
Pull thường xuyên              → git pull origin main hàng ngày         → Giảm conflicts lớn
Giao tiếp với team             → Thông báo files đang sửa               → Tránh sửa cùng lúc
Làm việc trên files khác nhau  → Phân chia công việc rõ ràng            → Ít conflicts hơn
Backup + push thường xuyên     → Commit + push backup trước thay đổi lớn → Dễ rollback, an toàn remote
```

## 🧹 GIAI ĐOẠN 7: BẢO TRÌ REPOSITORY

```
THAO TÁC DỌN DẸP               → LỆNH GIT                               → MỤC ĐÍCH
=======================================================================================
Xem files không track          → git clean -n                          → Preview files sẽ xóa
Xóa files không track          → git clean -f                          → Dọn dẹp working directory
Xóa remote tracking branches   → git remote prune origin               → Dọn dẹp references cũ
Garbage collection             → git gc --aggressive                    → Tối ưu repository size
Kiểm tra tính toàn vẹn         → git fsck                              → Verify repository integrity
```

```
TÁC VỤ BẢO TRÌ ĐỊNH KỲ         → TẦN SUẤT                               → LỢI ÍCH
=======================================================================================
Dọn dẹp branches cũ            → Hàng tuần                             → Giảm clutter
Xóa large files khỏi history   → Khi cần thiết                         → Giảm repository size
Tối ưu repository size         → Hàng tháng                            → Cải thiện performance
Kiểm tra tính toàn vẹn         → Hàng tháng                            → Phát hiện corruption sớm
```

## 🌿 GIAI ĐOẠN 8: NGUYÊN TẮC MAIN BRANCH DUY NHẤT

```
NGUYÊN TẮC MAIN BRANCH         → MÔ TẢ                                   → LỢI ÍCH
=======================================================================================
Chỉ làm việc trên main         → Tất cả thay đổi đều commit + push trên main → Workflow đơn giản
Không tạo nhánh phụ            → TUYỆT ĐỐI KHÔNG tạo feature/fix branch → Tránh phức tạp
Backup bằng commits + push     → Dùng "SAO LƯU: Trước [tên-tác-vụ]" + push → An toàn trên remote
Rollback bằng git reset        → Quay về commit trước khi có vấn đề     → Khôi phục nhanh chóng
```

## 🔄 GIAI ĐOẠN 9: KHÔI PHỤC VÀ ROLLBACK

```
THAO TÁC RECOVERY              → LỆNH GIT                               → KẾT QUẢ
=======================================================================================
Undo commit (giữ changes)      → git reset --soft HEAD~1               → Commit bị hủy, files staged
Undo commit (xóa changes)      → git reset --hard HEAD~1               → Commit và changes bị xóa
Revert commit cụ thể           → git revert [commit-hash]               → Tạo commit đảo ngược
Reset về commit cụ thể         → git reset --hard [commit-hash]         → Quay về trạng thái cũ
Khôi phục file đã xóa          → git checkout HEAD -- [filename]       → File được khôi phục
```

```
NGUYÊN TẮC RECOVERY AN TOÀN    → MÔ TẢ                                   → CÔNG CỤ HỖ TRỢ
=======================================================================================
Luôn backup + push trước recovery → Commit + push backup trước thao tác → git commit + git push main
Dùng git reflog tìm commits    → Xem lịch sử tất cả operations          → git reflog
Recovery trên main branch      → Thực hiện recovery trực tiếp trên main → git reset/revert
Ghi chép recovery actions      → Document những gì đã làm               → Commit message chi tiết
```

## 🗺️ TÍCH HỢP VỚI CÁC QUY TRÌNH KHÁC

```
CHUỖI QUY TRÌNH ĐIỂN HÌNH      → MÔ TẢ WORKFLOW
=======================================================================
Trước thay đổi code            → git.md (backup+push) → lập_trình.md → git.md (commit+push)
Vấn đề repository             → git.md (troubleshooting)
Hoàn thành dự án               → lập_trình.md → git.md (final commit+push)
Tái cấu trúc lớn               → git.md (backup+push) → tái_cấu_trúc.md → git.md (commit+push)
```

```
PHỐI HỢP VỚI QUY TRÌNH KHÁC    → TRÁCH NHIỆM GIT                        → TIMING
=======================================================================================
lập_trình.md                  → Backup + push trước implementation       → Trước khi code
tái_cấu_trúc.md               → Backup + push trước major changes        → Trước refactor
kế_hoạch.md                   → Commit + push completed tasks            → Sau hoàn thành
phân_tích.md                  → Không cần Git operations                 → Không áp dụng
```

## ✅ TIÊU CHÍ THÀNH CÔNG

```
TIÊU CHÍ ĐÁNH GIÁ              → CHUẨN CHẤP NHẬN                        → CÁCH KIỂM TRA
=======================================================================================
Repository status clean        → "nothing to commit, working tree clean" → git status
Changes được commit đầy đủ     → Tất cả files quan trọng đã commit      → git status
Remote đồng bộ                 → Local và remote khớp nhau              → git status
Không có conflicts             → Không có unmerged files                → git status
Backup commits đã tạo          → Có commits "SAO LƯU: Trước..."         → git log --oneline
Messages rõ ràng               → Commit messages mô tả đầy đủ           → git log --oneline
```

## 🚨 QUY TẮC AN TOÀN TUYỆT ĐỐI

```
QUY TẮC BẢNG MẬT               → MÔ TẢ                                   → HẬU QUẢ NẾU VI PHẠM
=======================================================================================
Luôn backup + push trước thay đổi lớn → Commit + push "SAO LƯU: Trước [tên-tác-vụ]" → Mất code khi có lỗi
Không force push bừa bãi       → Hiểu rõ hậu quả trước khi force        → Ghi đè work của người khác
Review trước khi commit + push → Chạy git diff trước commit và push     → Commit code lỗi lên remote
Không commit thông tin nhạy cảm → Không commit passwords, API keys      → Bảo mật bị lộ
```

**🎯 Quy trình này đảm bảo code safety và version control best practices!**
