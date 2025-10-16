# Google Sheets API Test

## Mục đích
Test khả năng đọc/ghi Google Sheets API với Service Account credentials.

## Cách sử dụng

### Option 1: Chạy script .bat (Khuyến nghị)
```bash
cd test
test-sheets.bat
```

### Option 2: Chạy trực tiếp với dotnet-script
```bash
cd test
dotnet script TestGoogleSheets.csx
```

## Yêu cầu
- .NET SDK 8.0+
- `dotnet-script` (script .bat sẽ tự động cài nếu chưa có)

## Cài đặt dotnet-script thủ công
```bash
dotnet tool install -g dotnet-script
```

## Test nội dung

### Test 1: Đọc dữ liệu từ Sheet
- Kết nối Google Sheets API
- Đọc toàn bộ dữ liệu từ Sheet
- Hiển thị số lượng rows và header

### Test 2: Ghi dữ liệu test lên Sheet
- Tạo test entry với Hardware ID dạng `HW-TEST-yyyyMMdd-HHmmss`
- Ghi vào Sheet
- Xác nhận ghi thành công

## Kết quả mong đợi

### ✅ Thành công
```
✅ Google Sheets service initialized
✅ SUCCESS: Found X rows
✅ SUCCESS: Test data written to Sheet
🎉 ALL TESTS PASSED!
```

### ❌ Lỗi phổ biến

#### 1. Spreadsheet chưa được share
```
🚫 Google API Exception:
   Status: Forbidden
   - notFound: Requested entity was not found
```
**Giải pháp:** Share Spreadsheet cho Service Account email (xem trong credentials file)

#### 2. Credentials file không tồn tại
```
❌ No credentials file found in: ...
```
**Giải pháp:** Đảm bảo có file JSON key trong thư mục `json key/`

#### 3. Spreadsheet ID sai
```
🚫 Google API Exception:
   - notFound: Unable to parse range
```
**Giải pháp:** Kiểm tra lại SPREADSHEET_ID trong TestGoogleSheets.csx

## Thông tin Sheet hiện tại
- **Spreadsheet ID:** `16q3Fj9uB51YLzMuomQxLbC28oVwp7iDjaDIEOsXvn-c`
- **Sheet Name:** `AutoTrans_Licenses`
- **Service Account:** (xem trong JSON credentials file)

## Troubleshooting

### Nếu dotnet-script không hoạt động
Restart terminal hoặc thêm vào PATH:
```
%USERPROFILE%\.dotnet\tools
```

### Nếu test pass nhưng app vẫn không ghi Sheet
- Kiểm tra Service Account email có khớp không
- Kiểm tra Spreadsheet ID có đúng không
- Kiểm tra timeout settings (hiện tại: 30s)
