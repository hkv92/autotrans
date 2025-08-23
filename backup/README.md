# 📁 THƯ MỤC BACKUP

## 🎯 MỤC TIÊU
Thư mục này chứa backup files trước khi sửa code để đảm bảo an toàn.

## 📋 CÁCH DÙNG

### **Backup file đơn lẻ:**
```bash
cp [file-cần-sửa] backup/[file-name]_$(date +%Y%m%d_%H%M%S).bak
```

### **Backup toàn bộ project:**
```bash
cp -r . backup/full_backup_$(date +%Y%m%d_%H%M%S)
```

### **Khôi phục file:**
```bash
cp backup/[file-name]_[timestamp].bak [file-gốc]
```

### **Khôi phục toàn bộ:**
```bash
cp -r backup/full_backup_[timestamp]/* .
```

## 📝 LƯU Ý
- Backup trước mỗi lần sửa code quan trọng
- Timestamp format: YYYYMMDD_HHMMSS
- Giữ backup ít nhất 1 tuần
- Xóa backup cũ khi không cần
