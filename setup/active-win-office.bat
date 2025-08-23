@echo off
setlocal EnableDelayedExpansion
title Kích hoạt Window - Office
chcp 65001 >nul

echo ===================================================
echo =                   AUTO  SETUP                   =
echo ===================================================
echo.



:: Kiểm tra Windows & Office Activator
echo [CHECK] Đang kiểm tra Windows & Office Activator...

:: Kiểm tra thư mục activate-win-office trước
if exist "C:\activate-win-office\auto-activate.cmd" (
    echo [FOUND] Đã có activate-win-office tại C:\activate-win-office
    echo [ACTIVATE] Đang chạy auto-activate.cmd với quyền quản trị...

    :: Chạy auto-activate.cmd với quyền admin
	chcp 1258 >nul
    powershell -Command "Start-Process 'C:\activate-win-office\auto-activate.cmd' -Verb RunAs -Wait"
	chcp 65001 >nul

    if !errorlevel! equ 0 (
        echo [SUCCESS] Đã chạy Windows & Office Activator!
        set /a AUTO_INSTALL_COUNT+=1
        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! ACTIVATOR
    ) else (
        echo [INFO] Người dùng có thể đã hủy hoặc activator gặp lỗi
    )
) else (
    echo [MISSING] Windows & Office Activator chưa có sẵn
    echo [CLONE] Đang clone activate-win-office từ GitHub...

    :: Xóa thư mục cũ nếu có (nhưng không có auto-activate.cmd)
    if exist "C:\activate-win-office" rmdir /s /q "C:\activate-win-office" >nul 2>&1

    :: Clone repo về C:\activate-win-office
    git clone https://github.com/hkv92/activate-win-office.git "C:\activate-win-office" >nul 2>&1

    if !errorlevel! equ 0 (
        echo [CLONE] Clone activate-win-office thành công

        :: Tìm file auto-activate.cmd trong repo
        if exist "C:\activate-win-office\auto-activate.cmd" (
            echo [ACTIVATE] Đang chạy auto-activate.cmd với quyền quản trị...

            :: Chạy auto-activate.cmd với quyền admin
            powershell -Command "Start-Process 'C:\activate-win-office\auto-activate.cmd' -Verb RunAs -Wait"

            if !errorlevel! equ 0 (
                echo [SUCCESS] Đã kich hoạt Windows & Office
                set /a AUTO_INSTALL_COUNT+=1
                set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! ACTIVATOR
            ) else (
                echo [INFO] Người dùng có thể đã hủy hoặc activator gặp lỗi
            )
        ) else (
            echo [ERROR] Không tìm thấy auto-activate.cmd trong repo!
        )

        :: Giữ nguyên thư mục C:\activate-win-office (không xóa)
        echo [INFO] Thư mục activate-win-office được giữ tại C:\activate-win-office
    ) else (
        echo [ERROR] Không thể clone activate-win-office từ GitHub!
        echo [INFO] Kiểm tra kết nối mạng và Git đã được cài đặt
    )
)