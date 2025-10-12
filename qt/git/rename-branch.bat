@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

echo ========================================
echo 🔧 SỬA LỖI TRACKING SAU KHI ĐỔI TÊN NHÁNH
echo ========================================
echo.
echo 💡 Script này dành cho tình huống:
echo    • Đã đổi tên nhánh bằng GitHub Desktop
echo    • Nhưng vẫn tracking vào nhánh cũ
echo    • Cần cập nhật tracking cho đúng
echo.

REM Bước 1: Kiểm tra tình trạng hiện tại
echo 🔍 BƯỚC 1: PHÂN TÍCH TÌNH TRẠNG HIỆN TẠI
echo ----------------------------------------
for /f "delims=" %%i in ('git branch --show-current') do set CURRENT_BRANCH=%%i

echo 📍 Nhánh local hiện tại: %CURRENT_BRANCH%
echo.
echo 📊 Trạng thái tracking hiện tại:
git branch -vv | findstr /C:"*"
echo.
echo 📋 Trạng thái Git:
git status
echo.

REM Bước 2: Kiểm tra nhánh remote có tồn tại chưa
echo 🔍 BƯỚC 2: KIỂM TRA NHÁNH REMOTE
echo ----------------------------------------
echo 🔎 Kiểm tra xem nhánh "%CURRENT_BRANCH%" đã có trên GitHub chưa...
set REMOTE_EXISTS=
for /f "delims=" %%i in ('git ls-remote --heads origin "%CURRENT_BRANCH%" 2^>nul') do set REMOTE_EXISTS=%%i

if "%REMOTE_EXISTS%"=="" (
    echo ❌ Nhánh "%CURRENT_BRANCH%" chưa có trên remote
    echo 📤 Cần push nhánh lên GitHub trước
    echo.
    set /p CONFIRM_PUSH=Bạn có muốn push nhánh lên GitHub? (y/N):
    if /i not "!CONFIRM_PUSH!"=="y" (
        echo ⏸️  Đã hủy thao tác
        pause
        exit /b
    )

    echo 🚀 Đang push nhánh "%CURRENT_BRANCH%" lên GitHub...
    git push origin "%CURRENT_BRANCH%"
    if errorlevel 1 (
        echo ❌ Lỗi khi push nhánh
        pause
        exit /b
    )
    echo ✅ Đã push nhánh thành công
) else (
    echo ✅ Nhánh "%CURRENT_BRANCH%" đã có trên remote
)
echo.
pause
REM Bước 3: Cập nhật tracking
echo 🔗 BƯỚC 3: CẬP NHẬT TRACKING
echo ----------------------------------------
echo 🔧 Đang cập nhật tracking để nhánh local theo dõi đúng nhánh remote...
git branch --set-upstream-to=origin/"%CURRENT_BRANCH%"
if errorlevel 1 (
    echo ❌ Lỗi khi cập nhật tracking
    pause
    exit /b
) else (
    echo ✅ Đã cập nhật tracking thành công
)
echo.
pause
REM Bước 4: Kiểm tra kết quả
echo 🎯 BƯỚC 4: KIỂM TRA KẾT QUẢ
echo ----------------------------------------
echo 📊 Trạng thái sau khi sửa tracking:
git status
echo.
echo 📋 Tracking relationship hiện tại:
git branch -vv | findstr /C:"*"
echo.
pause
REM Bước 5: Tóm tắt kết quả
echo 🎊 BƯỚC 5: TÓM TẮT KẾT QUẢ
echo ----------------------------------------
echo ✅ Đã sửa lỗi tracking thành công!
echo.
echo 📋 Kết quả:
echo    • Nhánh local: "%CURRENT_BRANCH%"
echo    • Đang tracking: "origin/%CURRENT_BRANCH%"
echo    • Trạng thái: Đã đồng bộ
echo.
echo 💡 Bây giờ bạn có thể:
echo    • Mở GitHub Desktop → sẽ thấy tracking đúng
echo    • Push/Pull sẽ hoạt động với nhánh đúng tên
echo    • Không còn bị push lên nhánh cũ
echo.
echo 🎯 Vấn đề tracking đã được giải quyết hoàn toàn!
echo.

pause
