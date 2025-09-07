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

:: Clean build cũ
dotnet clean --verbosity quiet >nul 2>&1

:: Clear NuGet cache để tránh lỗi package corruption
dotnet nuget locals all --clear >nul 2>&1

:: Restore NuGet packages
echo 📦 Khôi phục gói...
dotnet restore --verbosity minimal >nul 2>&1
if errorlevel 1 (
    echo ❌ Khôi phục gói thất bại!
    echo 💡 Kiểm tra kết nối mạng và thử lại
    exit /b 1
)

:: Kiểm tra packages quan trọng đã được restore chưa
if not exist "%USERPROFILE%\.nuget\packages\communitytoolkit.mvvm" (
    echo 🔄 Retry khôi phục...
    dotnet restore --force --verbosity minimal >nul 2>&1
    if errorlevel 1 (
        echo ❌ Khôi phục thất bại!
        exit /b 1
    )
)

echo 🚀 PHIÊN BẢN DEBUG - CHẾ ĐỘ PHÁT TRIỂN

:: Chạy thẳng DEBUG BUILD - không cần menu
goto DEBUG_BUILD

:DEBUG_BUILD
echo 🔧 Đang build DEBUG...
:: Force clean để tránh cache XAML
dotnet clean --configuration Debug >nul 2>&1
if not exist logs mkdir logs >nul 2>&1
chcp 1258 >nul
powershell "dotnet build --configuration Debug --verbosity quiet 2>&1 | Tee-Object -FilePath logs/build.log" >nul
chcp 65001 >nul
goto CHECK_BUILD_RESULT



:CHECK_BUILD_RESULT
if errorlevel 1 (
    echo ❌ BUILD THẤT BẠI
    echo 💡 Kiểm tra lỗi compile ở trên
    exit /b 1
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
pause

