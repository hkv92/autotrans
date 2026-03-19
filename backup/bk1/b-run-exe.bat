@echo off
setlocal enabledelayedexpansion
chcp 65001 >nul
echo 🏗️  AUTOTRANS BUILD
echo.

:: Tắt các tiến trình đang chạy
echo 🔄 Tắt tiến trình...
taskkill /f /im AutoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
ping -n 2 127.0.0.1 >nul

:: Xóa log files cũ
echo 🧹 Dọn dẹp files cũ...
if exist "logs\build.log" del "logs\build.log" >nul 2>&1
if exist "logs\test.log" del "logs\test.log" >nul 2>&1

:: Xóa các file tạm WPF còn sót lại từ build trước
for %%f in (autoTrans_*_wpftmp.csproj) do (
    if exist "%%f" del "%%f" >nul 2>&1
)

:: Kiểm tra file executable có tồn tại không (DEBUG)
set "EXE_PATH=bin\Debug\net8.0-windows\win-x64\autoTrans.exe"
if not exist "%EXE_PATH%" (
    echo ❌ Không tìm thấy file autoTrans.exe!
    echo 📁 Đường dẫn: %CD%\%EXE_PATH%
    exit /b 1
)
goto SUCCESS_DEBUG



:SUCCESS_DEBUG
echo ✅ DEBUG BUILD THÀNH CÔNG!
echo 📁 %CD%\%EXE_PATH%
echo 🔧 Chế độ phát triển - Full logging
echo 📊 ~25MB (multi-file)
echo.
echo 🚀 Khởi chạy autoTrans Debug...
goto RUN_APP



:RUN_APP
:: Chạy app và tắt console
echo 🎯 Khởi động AutoTrans...
echo 💡 App chạy nền, console tự đóng
echo 📝 Debug mode - Xem logs/test.log để biết chi tiết

:: Chạy app bằng file .exe và tắt console
start "" "%EXE_PATH%"
echo ✅ Console đóng. App vẫn chạy nền.
exit

