@echo off
setlocal EnableDelayedExpansion
title Tháo và cài coccoc
chcp 65001 >nul

echo ===================================================
echo =            GỠ VÀ CÀI ĐẶT COCCOC               =
echo ===================================================
echo.

echo ===================================================
echo =         PHẦN 1: KIỂM TRA HIỆN TRẠNG           =
echo ===================================================
echo [CHECK] Đang kiểm tra CocCoc Browser hiện tại...

:: Dùng winget list và lọc kết quả
winget list --id CocCoc.CocCoc --exact | findstr /I "CocCoc" >nul
set COCCOC_FOUND=%errorlevel%

if %COCCOC_FOUND% equ 0 (
    echo [FOUND] CocCoc Browser đã được cài đặt
    echo.
    echo ===================================================
    echo =         PHẦN 2: DỌN DẸP DỮ LIỆU CŨ           =
    echo ===================================================
    echo [CLEANUP] Đang xóa cookie và dữ liệu CocCoc...

    :: Đóng tất cả tiến trình CocCoc trước khi xóa
    taskkill /f /im "browser.exe" >nul 2>&1
    taskkill /f /im "coccoc.exe" >nul 2>&1
    timeout /t 2 /nobreak >nul

    :: Xóa thư mục dữ liệu người dùng CocCoc
    if exist "%LOCALAPPDATA%\CocCoc" (
        echo [DELETE] Đang xóa dữ liệu CocCoc tại %LOCALAPPDATA%\CocCoc
        rmdir /s /q "%LOCALAPPDATA%\CocCoc" >nul 2>&1
        if exist "%LOCALAPPDATA%\CocCoc" (
            echo [WARNING] Một số file CocCoc có thể chưa xóa được (đang sử dụng)
        ) else (
            echo [SUCCESS] Đã xóa dữ liệu CocCoc thành công
        )
    )

    :: Xóa thư mục cache CocCoc
    if exist "%APPDATA%\CocCoc" (
        echo [DELETE] Đang xóa cache CocCoc tại %APPDATA%\CocCoc
        rmdir /s /q "%APPDATA%\CocCoc" >nul 2>&1
    )

    :: Xóa registry entries của CocCoc (nếu có)
    echo [REGISTRY] Đang dọn dẹp registry CocCoc...
    reg delete "HKCU\Software\CocCoc" /f >nul 2>&1
    reg delete "HKLM\Software\CocCoc" /f >nul 2>&1

    echo.
    echo [UNINSTALL] Đang gỡ cài đặt CocCoc cũ...

    :: Gỡ cài đặt CocCoc bằng winget
    winget uninstall CocCoc.CocCoc --silent

    if !errorlevel! equ 0 (
        echo [SUCCESS] Đã gỡ cài đặt CocCoc thành công!
    ) else (
        echo [WARNING] Gỡ cài đặt CocCoc có thể chưa hoàn toàn
        echo [INFO] Sẽ tiếp tục cài đặt phiên bản mới
    )

    :: Đợi một chút để hệ thống dọn dẹp
    timeout /t 3 /nobreak >nul
) else (
    echo [NOT FOUND] CocCoc Browser chưa được cài đặt
    echo [INFO] Sẽ tiến hành cài đặt mới
)

echo.
echo ===================================================
echo =         PHẦN 3: CÀI ĐẶT PHIÊN BẢN MỚI        =
echo ===================================================
echo [AUTO-INSTALL] Đang cài đặt CocCoc trong nền...

winget install CocCoc.CocCoc --accept-package-agreements --accept-source-agreements --silent

if !errorlevel! equ 0 (
    echo [SUCCESS] CocCoc đã được cài đặt!
    echo.
    echo ===================================================
    echo =              CÀI ĐẶT THÀNH CÔNG               =
    echo ===================================================
    echo [COMPLETE] CocCoc Browser đã được cài đặt mới
    echo [INFO] Bạn có thể mở CocCoc từ Start Menu
) else (
    echo [ERROR] Cài đặt CocCoc thất bại!
    echo.
    echo ===================================================
    echo =                   LỖI                          =
    echo ===================================================
    echo [FAILED] Không thể cài đặt CocCoc Browser
    echo [SUGGESTION] Thử cài thủ công từ: https://coccoc.com
)

echo.
echo [INFO] Script hoàn tất. Nhấn phím bất kỳ để đóng...
pause >nul