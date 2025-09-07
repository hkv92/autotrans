@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

echo ========================================
echo    AutoTrans - Inno Setup Installer
echo ========================================
echo.

:: Kiểm tra Inno Setup
set "INNO_PATH="
if exist "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" (
    set "INNO_PATH=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
) else if exist "C:\Program Files\Inno Setup 6\ISCC.exe" (
    set "INNO_PATH=C:\Program Files\Inno Setup 6\ISCC.exe"
) else (
    echo ❌ KHÔNG TÌM THẤY INNO SETUP!
    echo.
    echo 📥 Vui lòng tải và cài đặt Inno Setup từ:
    echo    https://jrsoftware.org/isdl.php
    echo.
    pause
    exit /b 1
)

echo ✅ Tìm thấy Inno Setup: %INNO_PATH%
echo.

:: Tạo thư mục output
if not exist "publish\installer" mkdir "publish\installer"

:: Build installer
echo 🔨 Đang build installer...
"%INNO_PATH%" "AutoTrans-Setup.iss"

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ✅ BUILD INSTALLER THÀNH CÔNG!
    echo.
    echo 📦 File installer: publish\installer\AutoTrans-Setup-v0.1.0.exe
    echo 📏 Kích thước: 
    for %%F in ("publish\installer\AutoTrans-Setup-v0.1.0.exe") do echo    %%~zF bytes
    echo.
    echo 🚀 Bạn có thể test installer ngay bây giờ!
    echo.
    
    :: Hỏi có muốn chạy installer không
    set /p "run_installer=Bạn có muốn chạy installer để test không? (y/n): "
    if /i "!run_installer!"=="y" (
        start "" "publish\installer\AutoTrans-Setup-v0.1.0.exe"
    )
) else (
    echo.
    echo ❌ BUILD INSTALLER THẤT BẠI!
    echo 📋 Kiểm tra lại file AutoTrans-Setup.iss
    echo.
)

echo.
pause
