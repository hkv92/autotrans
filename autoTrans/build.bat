@echo off
setlocal enabledelayedexpansion


title autoTrans Enterprise - Build - Run
chcp 65001 >nul

echo ===================================================
echo =         AUTOTRANS ENTERPRISE BUILD            =
echo ===================================================

:: Tắt các tiến trình nếu đang chạy
echo [KILL] Dang tat tien trinh neu dang chay...
taskkill /f /im autoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
:: Chờ một chút để đảm bảo ứng dụng đã đóng hoàn toàn
ping -n 2 127.0.0.1 >nul

:: Clean build cũ
echo [CLEAN] Xoa build cu...
dotnet clean --verbosity quiet

:: Restore NuGet packages (fix lỗi CommunityToolkit.Mvvm not found)
echo [RESTORE] Dang restore NuGet packages...
dotnet restore --verbosity minimal
if errorlevel 1 (
    echo [ERROR] NuGet restore that bai!
    echo [SUGGEST] Kiem tra ket noi mang va thu lai
    exit /b 1
)

echo.
echo [BUILD] Dang build autoTrans Enterprise...
echo [BUILD] Bao gom: Clean Architecture patterns
echo [BUILD] Bao gom: Dependency Injection container
echo [BUILD] Bao gom: Structured logging (Serilog)
echo.

:: Build project và tạo log file
echo [BUILD] Bắt đầu build và ghi log vào logs/build.log...
if not exist logs mkdir logs
chcp 1258 >nul
powershell "dotnet build --configuration Debug --verbosity minimal 2>&1 | Tee-Object -FilePath logs/build.log"
chcp 65001 >nul
if errorlevel 1 (
    echo.
    echo ===================================================
    echo =              BUILD THẤT BẠI                    =
    echo ===================================================
    echo [LOI] Build that bai. Kiem tra loi o tren.
    echo.
    echo [SUGGEST] Cac giai phap:
    echo 1. Kiem tra loi compile o tren
    echo 2. Kiem tra .NET 8 SDK da cai dung
    echo 3. Restart Command Prompt va thu lai
    echo.
    exit /b 1
)

:: Kiểm tra file executable có tồn tại không
set "EXE_PATH=bin\Debug\net8.0-windows\autoTrans.exe"
if not exist "%EXE_PATH%" (
    echo.
    echo ===================================================
    echo =          BUILD HOÀN TẤT NHƯNG CÓ LỖI           =
    echo ===================================================
    echo [ERROR] Khong tim thay file autoTrans.exe!
    echo [CHECK] Duong dan: %CD%\%EXE_PATH%
    echo [SUGGEST] Build co the chua hoan tat hoac bi loi
    echo.
    exit /b 1
)

echo.
echo ===================================================
echo =       BUILD THÀNH CÔNG!                        =
echo ===================================================
echo [SUCCESS] Ung dung da duoc build tai:
echo [PATH] %CD%\%EXE_PATH%

echo.
echo ===================================================
echo =       AUTOTRANS ENTERPRISE READY!             =
echo ===================================================
echo.
echo [INFO] Build hoan thanh thanh cong!
echo [INFO] App san sang de test thu cong.
echo.
echo [AUTO-CLOSE] Console se tu dong dong sau 3 giay...
timeout /t 3 >nul
exit

