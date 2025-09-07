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
echo =           BUILD MODE SELECTION               =
echo ===================================================
echo [1] DEBUG BUILD     - Development (multi-file + logging)
echo [2] RELEASE BUILD   - Portable EXE (single-file, no logging)
echo [3] INSTALLER BUILD - Full MSI installer (professional)
echo.
set /p choice="Chon build mode (1/2/3): "

if "%choice%"=="2" goto RELEASE_BUILD
if "%choice%"=="3" goto INSTALLER_BUILD
if "%choice%"=="1" goto DEBUG_BUILD
goto DEBUG_BUILD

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

:INSTALLER_BUILD
echo.
echo [BUILD] INSTALLER MODE - Professional MSI Package
echo [BUILD] Mục tiêu: AutoTransSetup.msi với full features
echo [BUILD] Kiến trúc: WiX Toolset installer
echo [BUILD] Cài đặt: C:\Program Files\AutoTrans\
echo.

:: Check if Release EXE already exists
if not exist "publish\autoTrans.exe" (
    echo [INFO] Cần Release EXE để tạo installer...
    echo [AUTO] Tự động build Release EXE...

    if exist publish rmdir /s /q publish
    if exist logs mkdir logs

    chcp 1258 >nul
    powershell "dotnet publish --configuration Release --output ./publish --self-contained true --verbosity minimal 2>&1 | Tee-Object -FilePath logs/build.log"
    chcp 65001 >nul

    if errorlevel 1 (
        echo [ERROR] Release build failed! Cannot create installer.
        goto CHECK_BUILD_RESULT
    )

    if not exist "publish\autoTrans.exe" (
        echo [ERROR] autoTrans.exe not found! Cannot create installer.
        goto CHECK_BUILD_RESULT
    )

    echo [SUCCESS] Release EXE created for installer!
) else (
    echo [INFO] Sử dụng Release EXE có sẵn: publish\autoTrans.exe
)

:: Build MSI Installer directly
echo [STEP] Build MSI installer với WiX Toolset...
cd installer
call build-installer.bat
cd ..

if exist "installer\output\AutoTransSetup.msi" (
    goto SUCCESS_INSTALLER
) else (
    echo [ERROR] MSI installer creation failed!
    goto CHECK_BUILD_RESULT
)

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
goto RUN_APP

:SUCCESS_INSTALLER
echo.
echo ===================================================
echo =     INSTALLER BUILD THÀNH CÔNG!              =
echo ===================================================
echo [SUCCESS] MSI installer da duoc tao tai:
echo [PATH] %CD%\installer\output\AutoTransSetup.msi
echo [MODE] Professional installer with full features
echo [SIZE] ~50MB (includes .NET Runtime)
echo.
echo [FEATURES] Installer bao gom:
echo - Cai dat vao: C:\Program Files\AutoTrans\
echo - Start Menu shortcut: "AutoTrans"
echo - Desktop shortcut (optional)
echo - Quick Launch shortcut (optional)
echo - Auto-start with Windows (optional)
echo - Add/Remove Programs entry
echo - Professional uninstall support
echo.
echo [DEPLOY] Huong dan deploy:
echo 1. Copy AutoTransSetup.msi den may khac
echo 2. Double-click de chay installer wizard
echo 3. Chon cac optional features
echo 4. Click Install - app se xuat hien trong Start Menu
echo.
echo [SUCCESS] Professional MSI installer ready!
echo [INFO] No auto-run for installer mode
echo.
exit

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
exit

