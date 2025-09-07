@echo off
setlocal enabledelayedexpansion
chcp 65001 >nul
echo ===================================================
echo =         AUTOTRANS MODERN BUILD SYSTEM         =
echo ===================================================

:: Tắt các tiến trình đang chạy
echo 🔄 Đang dọn dẹp và chuẩn bị...
taskkill /f /im AutoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
ping -n 2 127.0.0.1 >nul

:: Xóa files cũ
if exist "logs\build.log" del "logs\build.log" >nul 2>&1
if exist "logs\test.log" del "logs\test.log" >nul 2>&1
for %%f in (autoTrans_*_wpftmp.csproj) do (
    if exist "%%f" del "%%f" >nul 2>&1
)

:: Clean và restore
dotnet clean --verbosity quiet >nul 2>&1
dotnet nuget locals all --clear >nul 2>&1

echo 📦 Đang khôi phục gói...
dotnet restore --verbosity minimal
if errorlevel 1 (
    echo ❌ Restore thất bại!
    exit /b 1
)

:: Kiểm tra packages quan trọng
if not exist "%USERPROFILE%\.nuget\packages\communitytoolkit.mvvm" (
    echo 🔄 Retry restore...
    dotnet restore --force --verbosity minimal >nul 2>&1
    if errorlevel 1 (
        echo ❌ Restore thất bại!
        exit /b 1
    )
)

echo.
echo 🚀 RELEASE BUILD - PRODUCTION MODE
echo 📦 Tạo single-file EXE + Installer...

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
echo 🔨 Building single-file EXE...

:: Clean và publish
if exist publish rmdir /s /q publish
if exist logs mkdir logs
chcp 1258 >nul
dotnet publish --configuration Release --output ./publish --self-contained true --verbosity quiet > logs/build.log 2>&1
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
echo ✅ Build thành công!
for %%F in ("%EXE_PATH%") do (
    set /a "size_mb=%%~zF/1024/1024"
    echo 📦 App: %%~nxF - !size_mb! MB
)

:: ===== INNO SETUP INSTALLER BUILD =====
echo 🔨 Đang build installer...đợi chút nhé

:: Kiểm tra Inno Setup
set "INNO_PATH="
if exist "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" (
    set "INNO_PATH=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
) else if exist "C:\Program Files\Inno Setup 6\ISCC.exe" (
    set "INNO_PATH=C:\Program Files\Inno Setup 6\ISCC.exe"
) else (
    echo ❌ Inno Setup không tìm thấy - bỏ qua installer
    goto RUN_APP
)

:: Tạo thư mục output và build installer (ẩn output)
if not exist "publish\installer" mkdir "publish\installer"
"!INNO_PATH!" "AutoTrans-Setup.iss" > nul 2>&1

if !ERRORLEVEL! EQU 0 (
    echo ✅ INSTALLER BUILD THÀNH CÔNG!
    for %%F in ("publish\installer\autoTrans.exe") do (
        set /a "installer_size_mb=%%~zF/1024/1024"
        echo 📦 Installer: %%~nxF - !installer_size_mb! MB
    )
) else (
    echo ❌ Installer build thất bại
)
pause

