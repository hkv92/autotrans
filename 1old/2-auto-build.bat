
@echo off
setlocal enabledelayedexpansion
title AutoTrans POC - Week 1 Fn Key Detection
chcp 65001 >nul
color f0

echo ===================================================
echo =     AUTOTRANS POC - WEEK 1 FN KEY DETECTION   =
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
taskkill /f /im AutoTrans.POC.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
:: Chờ một chút để đảm bảo ứng dụng đã đóng hoàn toàn
ping -n 2 127.0.0.1 >nul

:: Clean build cũ
echo [CLEAN] Xoa build cu...
dotnet clean --verbosity quiet

echo.
echo [BUILD] Dang build Week 1 Fn Key Detection POC...
echo [BUILD] Bao gom: Real P/Invoke Windows API
echo [BUILD] Bao gom: Cross-laptop compatibility
echo [BUILD] Bao gom: Detailed logging va debugging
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
set "EXE_PATH=bin\Debug\net8.0-windows\AutoTrans.POC.exe"
if not exist "%EXE_PATH%" (
    echo.
    echo ===================================================
    echo =          BUILD HOÀN TẤT NHƯNG CÓ LỖI           =
    echo ===================================================
    echo [ERROR] Khong tim thay file AutoTrans.POC.exe!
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
echo =     WEEK 1 FN KEY DETECTION POC READY!        =
echo ===================================================
echo.
echo [TEST] Huong dan test Fn Key Detection:
echo 1. App se mo voi 2 tabs
echo 2. Click tab "Fn Key POC (Week 1)"
echo 3. Click "Start Fn Key Learning"
echo 4. Nhan Fn key tren laptop cua ban
echo 5. Kiem tra console cho detection messages
echo.
echo [SUCCESS] Dang khoi chay AutoTrans POC...
echo [INFO] Console se hien debug messages khi nhan Fn key
echo.

:: Chạy app
echo [RUN] Starting AutoTrans POC...
dotnet run --configuration Debug

echo.
echo [INFO] App da dong.
echo [RESULT] Kiem tra console output o tren de xem Fn key detection results.
echo.

