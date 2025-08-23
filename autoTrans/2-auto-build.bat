
@echo off
setlocal enabledelayedexpansion
title autoTrans Enterprise - Build & Run
chcp 65001 >nul

echo ===================================================
echo =         AUTOTRANS ENTERPRISE BUILD            =
echo ===================================================

echo [CHECK] Kiem tra .NET 8 SDK...
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo [LOI] .NET 8 SDK chua duoc cai dat.
    echo [INFO] Hay cai dat .NET 8 SDK truoc.
    pause
    exit /b 1
) else (
    echo [OK] Tim thay .NET 8 SDK
    for /f "tokens=*" %%a in ('dotnet --version 2^>nul') do (
        echo     Version: %%a
    )
)

echo.

:: Tắt các tiến trình nếu đang chạy
echo [KILL] Dang tat tien trinh neu dang chay...
taskkill /f /im autoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
:: Chờ một chút để đảm bảo ứng dụng đã đóng hoàn toàn
ping -n 2 127.0.0.1 >nul

:: Clean build cũ
echo [CLEAN] Xoa build cu...
dotnet clean --verbosity quiet

echo.
echo [BUILD] Dang build autoTrans Enterprise...
echo [BUILD] Bao gom: Clean Architecture patterns
echo [BUILD] Bao gom: Dependency Injection container
echo [BUILD] Bao gom: Structured logging (Serilog)
echo.

:: Build project
dotnet build --configuration Debug --verbosity minimal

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
    pause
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
    pause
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
echo [TEST] Huong dan test Enterprise App:
echo 1. App se mo voi enterprise UI
echo 2. Test Translation tab
echo 3. Test Settings configuration
echo 4. Check structured logging
echo 5. Verify dependency injection working
echo.
echo [SUCCESS] Dang khoi chay autoTrans Enterprise...
echo [INFO] Console se hien structured logging messages
echo.

:: Chạy app
echo [RUN] Starting autoTrans Enterprise...
dotnet run --configuration Debug

echo.
echo [INFO] App da dong.
echo [RESULT] Kiem tra console output o tren de xem enterprise app results.
echo.

