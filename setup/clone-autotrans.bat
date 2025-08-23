@echo off
setlocal EnableDelayedExpansion
title AutoTrans - Clone Project
chcp 65001 >nul

echo ===================================================
echo =              CLONE AUTOTRANS PROJECT           =
echo ===================================================
echo.

:: Lấy đường dẫn Desktop của người dùng hiện tại
for /f "tokens=3*" %%i in ('reg query "HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders" /v Desktop 2^>nul') do set DESKTOP_PATH=%%i %%j
if "!DESKTOP_PATH!"=="" set DESKTOP_PATH=%USERPROFILE%\Desktop

echo [INFO] Desktop path: !DESKTOP_PATH!
echo [TARGET] Thư mục đích: !DESKTOP_PATH!\autotrans
echo.

:: Kiểm tra Git có sẵn không
echo [CHECK] Đang kiểm tra Git...
git --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] Git chưa được cài đặt!
    echo [SOLUTION] Vui lòng chạy setup/auto-setup.bat trước để cài Git
    echo [INFO] Hoặc cài Git thủ công từ: https://git-scm.com/download/win
    goto :end_error
) else (
    for /f "tokens=*" %%a in ('git --version 2^>nul') do (
        echo [OK] %%a
    )
)

:: Kiểm tra thư mục autotrans đã tồn tại chưa
if exist "!DESKTOP_PATH!\autotrans" (
    echo [FOUND] Thư mục autotrans đã tồn tại tại Desktop
    echo.
    echo ===================================================
    echo =              LỰA CHỌN XỬ LÝ                   =
    echo ===================================================
    echo.
    echo [1] - XÓA thư mục cũ và clone lại (mất dữ liệu cũ)
    echo [2] - CẬP NHẬT thư mục hiện tại (git pull)
    echo [3] - BỎ QUA và giữ nguyên thư mục hiện tại
    echo.
    echo Nhấn 1, 2 hoặc 3 (không cần Enter):
    choice /c 123 /n
    set CHOICE=%errorlevel%
    
    if !CHOICE! equ 1 (
        echo 1 - Xóa và clone lại
        goto :delete_and_clone
    ) else if !CHOICE! equ 2 (
        echo 2 - Cập nhật thư mục hiện tại
        goto :update_existing
    ) else if !CHOICE! equ 3 (
        echo 3 - Bỏ qua
        goto :end_skip
    )
) else (
    echo [NEW] Thư mục autotrans chưa tồn tại - sẽ clone mới
    goto :clone_new
)

:delete_and_clone
echo.
echo [ACTION] Đang xóa thư mục cũ...
rmdir /s /q "!DESKTOP_PATH!\autotrans" >nul 2>&1
if exist "!DESKTOP_PATH!\autotrans" (
    echo [ERROR] Không thể xóa thư mục cũ! Có thể đang được sử dụng
    echo [SUGGESTION] Đóng tất cả ứng dụng đang sử dụng thư mục autotrans
    goto :end_error
)
echo [SUCCESS] Đã xóa thư mục cũ
goto :clone_new

:update_existing
echo.
echo [ACTION] Đang cập nhật thư mục hiện tại...
cd /d "!DESKTOP_PATH!\autotrans"
if %errorlevel% neq 0 (
    echo [ERROR] Không thể truy cập thư mục autotrans
    goto :end_error
)

echo [GIT] Đang thực hiện git pull...
git pull origin main
if %errorlevel% equ 0 (
    echo [SUCCESS] Cập nhật thành công!
    goto :end_success
) else (
    echo [WARNING] Git pull gặp lỗi, thử git pull origin master...
    git pull origin master
    if %errorlevel% equ 0 (
        echo [SUCCESS] Cập nhật thành công!
        goto :end_success
    ) else (
        echo [ERROR] Không thể cập nhật! Có thể có xung đột hoặc thay đổi local
        echo [SUGGESTION] Hãy kiểm tra git status và xử lý xung đột thủ công
        goto :end_error
    )
)

:clone_new
echo.
echo [ACTION] Đang clone AutoTrans từ GitHub...
echo [SOURCE] https://github.com/hkv92/autotrans.git
echo [TARGET] !DESKTOP_PATH!\autotrans
echo.

cd /d "!DESKTOP_PATH!"
git clone https://github.com/hkv92/autotrans.git autotrans

if %errorlevel% equ 0 (
    echo.
    echo [SUCCESS] Clone AutoTrans thành công!
    
    :: Kiểm tra một số file quan trọng
    if exist "!DESKTOP_PATH!\autotrans\autoTrans.sln" (
        echo [VERIFY] ✓ Tìm thấy autoTrans.sln
    )
    if exist "!DESKTOP_PATH!\autotrans\2-auto-build.bat" (
        echo [VERIFY] ✓ Tìm thấy 2-auto-build.bat
    )
    if exist "!DESKTOP_PATH!\autotrans\README.md" (
        echo [VERIFY] ✓ Tìm thấy README.md
    )
    
    goto :end_success
) else (
    echo.
    echo [ERROR] Clone AutoTrans thất bại!
    echo [POSSIBLE CAUSES]:
    echo - Không có kết nối internet
    echo - Repository không tồn tại hoặc private
    echo - Git chưa được cấu hình đúng
    echo.
    echo [MANUAL SOLUTION]:
    echo 1. Kiểm tra kết nối mạng
    echo 2. Truy cập: https://github.com/hkv92/autotrans
    echo 3. Download ZIP và giải nén vào Desktop
    goto :end_error
)

:end_success
echo.
echo ===================================================
echo =              CLONE THÀNH CÔNG                  =
echo ===================================================
echo [SUCCESS] AutoTrans đã sẵn sàng tại Desktop!
echo [PATH] !DESKTOP_PATH!\autotrans
echo.
echo [NEXT STEPS]:
echo 1. Chạy setup/auto-setup.bat để cài môi trường
echo 2. Chạy 2-auto-build.bat để build dự án
echo.
goto :end

:end_skip
echo.
echo ===================================================
echo =                  BỎ QUA                        =
echo ===================================================
echo [SKIP] Giữ nguyên thư mục autotrans hiện tại
echo [PATH] !DESKTOP_PATH!\autotrans
echo.
goto :end

:end_error
echo.
echo ===================================================
echo =                   LỖI                          =
echo ===================================================
echo [ERROR] Không thể hoàn thành clone AutoTrans
echo [SUGGESTION] Kiểm tra lại các yêu cầu và thử lại
echo.
goto :end

:end
echo [INFO] Script hoàn tất. Nhấn phím bất kỳ để đóng...
pause >nul
