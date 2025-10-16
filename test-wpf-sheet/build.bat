@echo off
chcp 65001 >nul
echo ========================================
echo 🏗️  TEST SHEET APP - BUILD AND RUN
echo ========================================
echo.

:: Tắt tiến trình đang chạy
echo 🔄 Tắt tiến trình cũ...
taskkill /f /im TestSheetApp.exe >nul 2>&1
ping -n 1 127.0.0.1 >nul

:: Build app
echo 🔧 Đang build...
dotnet build --configuration Debug --verbosity quiet
if errorlevel 1 (
    echo.
    echo ❌ BUILD THẤT BẠI
    echo 💡 Kiểm tra lỗi compile ở trên
    pause
    exit /b 1
)

:: Kiểm tra file executable
set "EXE_PATH=bin\Debug\net8.0-windows\TestSheetApp.exe"
if not exist "%EXE_PATH%" (
    echo.
    echo ❌ Không tìm thấy file TestSheetApp.exe!
    echo 📁 Đường dẫn: %CD%\%EXE_PATH%
    pause
    exit /b 1
)

echo ✅ BUILD THÀNH CÔNG!
echo.

:: Chạy app
echo 🚀 Khởi chạy TestSheetApp...
start "" "%EXE_PATH%"

echo.
echo ========================================
echo ✅ App đã khởi động!
echo ========================================
echo.
timeout /t 2 >nul
exit

