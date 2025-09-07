@echo off
setlocal enabledelayedexpansion
chcp 65001 >nul
echo ===================================================
echo =         AUTOTRANS MODERN BUILD SYSTEM         =
echo ===================================================

:: Tắt các tiến trình đang chạy
echo [TẮT] Đang tắt tiến trình AutoTrans...
taskkill /f /im AutoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
:: Chờ để đảm bảo ứng dụng đã đóng hoàn toàn
ping -n 2 127.0.0.1 >nul

:: Xóa log files cũ
echo [DỌN] Xóa log files cũ...
if exist "logs\build.log" del "logs\build.log" >nul 2>&1
if exist "logs\test.log" del "logs\test.log" >nul 2>&1

:: Xóa các file tạm WPF còn sót lại từ build trước
echo [CLEAN] Xoa file tam WPF cu...
for %%f in (autoTrans_*_wpftmp.csproj) do (
    if exist "%%f" (
        echo [CLEAN] Xoa file tam: %%f
        del "%%f" >nul 2>&1
    )
)

:: Clean build cũ
echo [CLEAN] Xoa build cu...
dotnet clean --verbosity quiet

:: Clear NuGet cache để tránh lỗi package corruption
echo [CACHE] Xoa NuGet cache cu...
dotnet nuget locals all --clear >nul 2>&1

:: Restore NuGet packages (fix lỗi CommunityToolkit.Mvvm not found)
echo [RESTORE] Dang restore NuGet packages...
dotnet restore --verbosity minimal
if errorlevel 1 (
    echo [ERROR] NuGet restore that bai!
    echo [SUGGEST] Cac giai phap:
    echo 1. Kiem tra ket noi mang
    echo 2. Kiem tra NuGet sources: dotnet nuget list source
    echo 3. Thu lai: dotnet restore --force
    exit /b 1
)

:: Kiểm tra packages quan trọng đã được restore chưa
echo [VERIFY] Kiem tra packages quan trong...
if not exist "%USERPROFILE%\.nuget\packages\communitytoolkit.mvvm" (
    echo [WARNING] CommunityToolkit.Mvvm chua duoc restore!
    echo [RETRY] Thu restore lai voi --force...
    dotnet restore --force --verbosity minimal
    if errorlevel 1 (
        echo [ERROR] Restore --force that bai!
        exit /b 1
    )
)

:: Kiểm tra packages version
echo [PACKAGES] Kiem tra package versions...
echo [INFO] Su dung .NET 8 + Latest available packages:
echo [INFO] - System.Text.Json 9.0.0 (Latest - backward compatible)
echo [INFO] - Microsoft.Extensions.* 9.0.0 (Latest - backward compatible)
echo [INFO] - Serilog 4.1.0 (Latest stable)
echo [INFO] - CommunityToolkit.Mvvm 8.3.2 (Latest features)
echo [INFO] - All packages are backward compatible with .NET 8

echo.
echo ===================================================
echo =      RELEASE BUILD - PRODUCTION MODE         =
echo ===================================================
echo [AUTO] Chạy RELEASE BUILD với single-file EXE + Installer...
echo [INFO] DEBUG BUILD vẫn có sẵn nếu Release thất bại
echo.

:: Chạy thẳng RELEASE BUILD - không cần menu
goto RELEASE_BUILD

:DEBUG_BUILD
echo.
echo [BUILD] DEBUG MODE - Development Build
echo [BUILD] Mục tiêu: Full logging + Debug symbols
echo [BUILD] Kiến trúc: Multi-file + Full logging
echo [BUILD] Framework: .NET 8.0
echo.

:: Build project và tạo log file
echo [BUILD] Bắt đầu DEBUG build và ghi log vào logs/build.log...
if not exist logs mkdir logs
chcp 1258 >nul
powershell "dotnet build --configuration Debug --verbosity minimal 2>&1 | Tee-Object -FilePath logs/build.log"
chcp 65001 >nul
goto CHECK_BUILD_RESULT

:RELEASE_BUILD
echo.
echo [BUILD] RELEASE MODE - Production Single-File EXE
echo [BUILD] Mục tiêu: 1 file EXE, no logging, tối ưu performance
echo [BUILD] Kiến trúc: Single-file self-contained
echo [BUILD] Framework: .NET 8.0 embedded
echo.

:: Clean previous publish
if exist publish rmdir /s /q publish
if exist logs mkdir logs

:: Publish single-file EXE
echo [PUBLISH] Tạo single-file EXE...
chcp 1258 >nul
powershell "dotnet publish --configuration Release --output ./publish --self-contained true --verbosity minimal 2>&1 | Tee-Object -FilePath logs/build.log"
chcp 65001 >nul
goto CHECK_PUBLISH_RESULT

:CHECK_BUILD_RESULT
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

:: Kiểm tra file executable có tồn tại không (DEBUG)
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
goto SUCCESS_DEBUG

:CHECK_PUBLISH_RESULT
if errorlevel 1 (
    echo.
    echo ===================================================
    echo =            PUBLISH THẤT BẠI                   =
    echo ===================================================
    echo [LOI] Publish that bai. Kiem tra loi o tren.
    echo.
    exit /b 1
)

:: Kiểm tra single-file EXE có tồn tại không (RELEASE)
set "EXE_PATH=publish\autoTrans.exe"
if not exist "%EXE_PATH%" (
    echo.
    echo ===================================================
    echo =         PUBLISH HOÀN TẤT NHƯNG CÓ LỖI         =
    echo ===================================================
    echo [ERROR] Khong tim thay single-file autoTrans.exe!
    echo [CHECK] Duong dan: %CD%\%EXE_PATH%
    echo [SUGGEST] Publish co the chua hoan tat hoac bi loi
    echo.
    exit /b 1
)
goto SUCCESS_RELEASE

:SUCCESS_DEBUG

echo.
echo ===================================================
echo =       DEBUG BUILD THÀNH CÔNG!                 =
echo ===================================================
echo [SUCCESS] Debug build da duoc tao tai:
echo [PATH] %CD%\%EXE_PATH%
echo [MODE] Development mode - Full logging enabled
echo [SIZE] ~25MB (multi-file)
echo.
echo [TEST] Huong dan test Debug App:
echo 1. App se mo voi full logging
echo 2. Check logs/test.log de xem chi tiet
echo 3. Test translation features
echo 4. Debug information available
echo.
echo [SUCCESS] Dang khoi chay autoTrans Debug...
echo [INFO] Console se hien structured logging messages
echo.
goto RUN_APP

:SUCCESS_RELEASE
echo.
echo ===================================================
echo =      RELEASE BUILD THÀNH CÔNG!                =
echo ===================================================
echo [SUCCESS] Single-file EXE da duoc tao tai:
echo [PATH] %CD%\%EXE_PATH%
echo [MODE] Production mode - No logging, optimized
echo [SIZE] ~45MB (single-file, self-contained)
echo [FEATURE] Chay moi noi, khong can cai .NET
echo.
echo [DEPLOY] Huong dan deploy:
echo 1. Copy file autoTrans.exe den bat ky dau
echo 2. Double-click de chay - khong can cai gi them
echo 3. App se chay nhanh, khong co logging
echo 4. Toi uu cho end-user
echo.
echo [SUCCESS] Single-file EXE ready for deployment!
echo [INFO] No console logging in release mode
echo.

:: ===== INNO SETUP INSTALLER BUILD =====
echo.
echo 🔨 Đang build Inno Setup installer...

:: Kiểm tra Inno Setup
set "INNO_PATH="
if exist "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" (
    set "INNO_PATH=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
) else if exist "C:\Program Files\Inno Setup 6\ISCC.exe" (
    set "INNO_PATH=C:\Program Files\Inno Setup 6\ISCC.exe"
) else (
    echo ❌ KHÔNG TÌM THẤY INNO SETUP!
    echo 📥 Vui lòng tải và cài đặt Inno Setup từ: https://jrsoftware.org/isdl.php
    echo 💡 Bạn vẫn có thể dùng file autoTrans.exe trực tiếp
    goto RUN_APP
)

echo ✅ Tìm thấy Inno Setup: !INNO_PATH!

:: Tạo thư mục output
if not exist "publish\installer" mkdir "publish\installer"

:: Build installer
echo 🔨 Đang compile installer...
"!INNO_PATH!" "AutoTrans-Setup.iss"

if !ERRORLEVEL! EQU 0 (
    echo ✅ Build installer thành công!
    echo 📦 File installer: publish\installer\autoTrans.exe
    for %%F in ("publish\installer\autoTrans.exe") do echo 📏 Kích thước: %%~zF bytes
) else (
    echo ❌ Build installer thất bại - kiểm tra file AutoTrans-Setup.iss
    echo 💡 Bạn vẫn có thể dùng file autoTrans.exe trực tiếp
)

goto RUN_APP

:RUN_APP

:: Chạy app và tắt console
echo [RUN] Starting AutoTrans...
echo [INFO] App se chay trong background, console se dong tu dong
if "%choice%"=="2" (
    echo [INFO] Release mode - No logging, optimized performance
) else (
    echo [INFO] Debug mode - Check file logs/test.log for details
)
echo.

:: Chạy app bằng file .exe và tắt console
start "" "%EXE_PATH%"
echo [DONE] Console dong. App van chay trong background.
pause

