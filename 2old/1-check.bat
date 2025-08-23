@echo off
setlocal enabledelayedexpansion
title AutoTrans - .NET 8 SDK Checker & Installer
chcp 65001 >nul

echo ===================================================
echo =        AUTOTRANS .NET 8 SDK CHECKER           =
echo ===================================================
echo.

:: Kiểm tra .NET SDK có tồn tại không
echo [CHECK] Đang kiểm tra .NET SDK...
dotnet --version >nul 2>&1
set DOTNET_EXISTS=%errorlevel%

if %DOTNET_EXISTS% neq 0 (
    echo [MISSING] .NET SDK chưa được cài đặt!
    goto :install_dotnet
)

:: Lấy version hiện tại
for /f "tokens=*" %%a in ('dotnet --version 2^>nul') do (
    set CURRENT_VERSION=%%a
)

echo [FOUND] .NET SDK hiện tại: %CURRENT_VERSION%

:: Kiểm tra version có phải 8.x.x không
echo %CURRENT_VERSION% | findstr /r "^8\." >nul
if %errorlevel% equ 0 (
    echo [OK] .NET 8 SDK đã được cài đặt đúng version!
    echo [SUCCESS] Môi trường đã sẵn sàng để build AutoTrans
    goto :end_success
) else (
    echo [WARNING] Version hiện tại không phải .NET 8.x.x
    echo [INFO] Cần cài đặt .NET 8 SDK để build AutoTrans
    goto :install_dotnet
)

:install_dotnet
echo.
echo ===================================================
echo =         CÀI ĐẶT .NET 8 SDK TỰ ĐỘNG            =
echo ===================================================
echo.

:: Kiểm tra winget có sẵn không
echo [CHECK] Kiểm tra Winget...
winget --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] Winget không có sẵn trên hệ thống này!
    echo.
    echo [MANUAL] Vui lòng cài đặt .NET 8 SDK thủ công:
    echo 1. Truy cập: https://dotnet.microsoft.com/download/dotnet/8.0
    echo 2. Tải về .NET 8 SDK cho Windows
    echo 3. Chạy file installer và làm theo hướng dẫn
    echo 4. Restart Command Prompt sau khi cài xong
    echo 5. Chạy lại script này để kiểm tra
    goto :end_error
)

echo [OK] Winget có sẵn, đang cài đặt .NET 8 SDK...
echo.
echo [INSTALL] Đang tải và cài đặt .NET 8 SDK...
echo [INFO] Quá trình này có thể mất vài phút...
echo.

winget install Microsoft.DotNet.SDK.8 --accept-package-agreements --accept-source-agreements

if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Cài đặt .NET 8 SDK thất bại!
    echo.
    echo [TROUBLESHOOT] Các giải pháp khác:
    echo 1. Chạy CMD với quyền Administrator
    echo 2. Kiểm tra kết nối internet
    echo 3. Cài đặt thủ công từ Microsoft
    echo.
    goto :end_error
)

echo.
echo [SUCCESS] Cài đặt .NET 8 SDK hoàn tất!
echo [INFO] Đang kiểm tra lại...

:: Refresh environment variables
call refreshenv >nul 2>&1

:: Kiểm tra lại sau khi cài
echo.
echo [VERIFY] Kiểm tra .NET SDK sau khi cài đặt...
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [WARNING] .NET SDK chưa được nhận diện!
    echo [SOLUTION] Vui lòng:
    echo 1. Restart Command Prompt
    echo 2. Chạy lại script này
    echo 3. Nếu vẫn lỗi, restart máy tính
    goto :end_warning
)

for /f "tokens=*" %%a in ('dotnet --version 2^>nul') do (
    set NEW_VERSION=%%a
)

echo [VERIFY] .NET SDK version sau cài đặt: %NEW_VERSION%

echo %NEW_VERSION% | findstr /r "^8\." >nul
if %errorlevel% equ 0 (
    echo [SUCCESS] .NET 8 SDK đã được cài đặt thành công!
    goto :end_success
) else (
    echo [WARNING] Version được cài không phải .NET 8.x.x
    echo [INFO] Có thể cần restart Command Prompt
    goto :end_warning
)

:end_success
echo.
echo ===================================================
echo =              KIỂM TRA THÀNH CÔNG               =
echo ===================================================
echo [READY] Môi trường đã sẵn sàng để build AutoTrans!
echo [NEXT] Bạn có thể chạy: .\2-auto-build.bat
echo.
goto :end

:end_warning
echo.
echo ===================================================
echo =                 CẦN KIỂM TRA                   =
echo ===================================================
echo [WARNING] Cài đặt hoàn tất nhưng cần restart CMD
echo [ACTION] Vui lòng:
echo 1. Đóng Command Prompt này
echo 2. Mở Command Prompt mới
echo 3. Chạy lại script để kiểm tra
echo.
goto :end

:end_error
echo.
echo ===================================================
echo =                   THẤT BẠI                     =
echo ===================================================
echo [ERROR] Không thể cài đặt .NET 8 SDK tự động
echo [MANUAL] Vui lòng cài đặt thủ công và thử lại
echo.
goto :end

:end
echo [INFO] Script hoàn tất. Nhấn phím bất kỳ để đóng...
pause >nul
