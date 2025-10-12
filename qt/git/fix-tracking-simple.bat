@echo off
chcp 65001 >nul

echo ========================================
echo 🔧 SỬA LỖI TRACKING - PHIÊN BẢN ĐỠN GIẢN
echo ========================================
echo.

REM Lấy tên nhánh hiện tại
for /f %%i in ('git branch --show-current') do set CURRENT_BRANCH=%%i

echo 📍 Nhánh hiện tại: %CURRENT_BRANCH%
echo.

REM Hiển thị tracking hiện tại
echo 📊 Tracking hiện tại:
git branch -vv | findstr /C:"*"
echo.

echo 🚀 Sẽ thực hiện:
echo    1. Push nhánh "%CURRENT_BRANCH%" lên GitHub
echo    2. Cập nhật tracking cho đúng
echo.

set /p CONFIRM=Bạn có đồng ý? (y/N): 
if /i not "%CONFIRM%"=="y" (
    echo ❌ Đã hủy
    pause
    exit /b
)

echo.
echo 📤 Đang push nhánh lên GitHub...
git push origin %CURRENT_BRANCH%

echo.
echo 🔗 Đang cập nhật tracking...
git branch --set-upstream-to=origin/%CURRENT_BRANCH%

echo.
echo 🎯 Kết quả:
git status
echo.
git branch -vv | findstr /C:"*"

echo.
echo ✅ Hoàn thành! GitHub Desktop giờ sẽ hoạt động đúng.
pause
