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
    echo [KILL] Đang đóng tất cả tiến trình CocCoc...
    taskkill /f /im "browser.exe" >nul 2>&1
    taskkill /f /im "coccoc.exe" >nul 2>&1
    taskkill /f /im "CocCoc.exe" >nul 2>&1
    taskkill /f /im "CocCocBrowser.exe" >nul 2>&1

    :: Đợi lâu hơn để đảm bảo tiến trình đã đóng hoàn toàn
    echo [WAIT] Đợi tiến trình đóng hoàn toàn...
    timeout /t 1 /nobreak >nul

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
    set UNINSTALL_RESULT=!errorlevel!

    if !UNINSTALL_RESULT! equ 0 (
        echo [SUCCESS] Đã gỡ cài đặt CocCoc thành công!
    ) else if !UNINSTALL_RESULT! equ 19 (
        echo [INFO] Exit code 19 - Có tiến trình đang chạy xung đột
        echo [SOLUTION] Đang thử gỡ cài đặt lần 2 sau khi đóng tiến trình...

        :: Thử đóng thêm các tiến trình khác có thể liên quan
        taskkill /f /im "chrome.exe" >nul 2>&1
        taskkill /f /im "msedge.exe" >nul 2>&1
        timeout /t 3 /nobreak >nul

        :: Thử gỡ cài đặt lần 2
        winget uninstall CocCoc.CocCoc --silent
        if !errorlevel! equ 0 (
            echo [SUCCESS] Gỡ cài đặt thành công ở lần thử thứ 2!
        ) else (
            echo [WARNING] Vẫn không thể gỡ hoàn toàn (có thể do tiến trình ẩn)
            echo [INFO] Sẽ tiếp tục cài đặt - winget sẽ tự động ghi đè
        )
    ) else (
        echo [WARNING] Gỡ cài đặt CocCoc gặp lỗi (exit code: !UNINSTALL_RESULT!)
        echo [INFO] Sẽ tiếp tục cài đặt phiên bản mới
    )

    :: Đợi lâu hơn để hệ thống dọn dẹp hoàn toàn
    echo [CLEANUP] Đang dọn dẹp hệ thống...
    timeout /t 5 /nobreak >nul
) else (
    echo [NOT FOUND] CocCoc Browser chưa được cài đặt
    echo [INFO] Sẽ tiến hành cài đặt mới
)
pause
echo.
echo ===================================================
echo =         PHẦN 3: CÀI ĐẶT PHIÊN BẢN MỚI        =
echo ===================================================
echo [AUTO-INSTALL] Đang cài đặt CocCoc trong nền...

:: Thêm retry mechanism cho cài đặt
set INSTALL_ATTEMPTS=0
:install_retry
set /a INSTALL_ATTEMPTS+=1
echo [ATTEMPT] Lần thử cài đặt thứ %INSTALL_ATTEMPTS%...

winget install CocCoc.CocCoc --accept-package-agreements --accept-source-agreements --silent
set INSTALL_RESULT=!errorlevel!

if !INSTALL_RESULT! equ 0 (
    echo [SUCCESS] CocCoc đã được cài đặt!
    echo.
    echo ===================================================
    echo =              CÀI ĐẶT THÀNH CÔNG               =
    echo ===================================================
    echo [COMPLETE] CocCoc Browser đã được cài đặt mới
    echo [INFO] Bạn có thể mở CocCoc từ Start Menu
    goto :install_success
) else (
    echo [WARNING] Cài đặt thất bại với exit code: !INSTALL_RESULT!

    if !INSTALL_ATTEMPTS! lss 2 (
        echo [RETRY] Đang thử lại sau 3 giây...
        timeout /t 3 /nobreak >nul
        goto :install_retry
    ) else (
        echo [ERROR] Cài đặt CocCoc thất bại sau 2 lần thử!
        echo.
        echo ===================================================
        echo =                   LỖI                          =
        echo ===================================================
        echo [FAILED] Không thể cài đặt CocCoc Browser
        echo [SUGGESTION] Thử cài thủ công từ: https://coccoc.com
        echo [POSSIBLE CAUSES]:
        echo - Kết nối mạng không ổn định
        echo - Windows Store/winget đang bận
        echo - Cần restart máy tính
    )
)

:install_success

echo.
echo [INFO] Script hoàn tất. Nhấn phím bất kỳ để đóng...
pause >nul