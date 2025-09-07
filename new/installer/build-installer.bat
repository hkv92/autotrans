@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

echo.
echo ===================================================
echo =         AUTOTRANS MSI INSTALLER BUILD         =
echo ===================================================
echo.

:: Check if WiX Toolset is installed
echo [CHECK] Kiem tra WiX Toolset...
set "WIX_PATH=C:\Program Files (x86)\WiX Toolset v3.11\bin"
set "CANDLE_EXE=%WIX_PATH%\candle.exe"
set "LIGHT_EXE=%WIX_PATH%\light.exe"

if not exist "%CANDLE_EXE%" (
    echo [ERROR] WiX Toolset khong duoc cai dat!
    echo [PATH] Khong tim thay: %CANDLE_EXE%
    echo [INFO] Download tai: https://wixtoolset.org/releases/
    echo [INFO] Hoac chay: powershell -Command "Invoke-WebRequest -Uri 'https://github.com/wixtoolset/wix3/releases/download/wix3112rtm/wix311.exe' -OutFile 'wix311.exe'; .\wix311.exe /quiet"
    echo.
    pause
    exit /b 1
)

if not exist "%LIGHT_EXE%" (
    echo [ERROR] WiX Toolset khong day du!
    echo [PATH] Khong tim thay: %LIGHT_EXE%
    echo [INFO] Reinstall WiX Toolset
    echo.
    pause
    exit /b 1
)

echo [SUCCESS] WiX Toolset da san sang!

:: Check if source EXE exists
set "SOURCE_EXE=..\publish\autoTrans.exe"
if not exist "%SOURCE_EXE%" (
    echo [ERROR] Khong tim thay autoTrans.exe!
    echo [PATH] %CD%\%SOURCE_EXE%
    echo [SUGGEST] Chay Release build truoc:
    echo           cd ..
    echo           build.bat
    echo           Chon option 2 (RELEASE BUILD)
    echo.
    pause
    exit /b 1
)

echo [SUCCESS] Tim thay autoTrans.exe: %SOURCE_EXE%

:: Check if icon exists
set "ICON_FILE=..\icon\autotrans.ico"
if not exist "%ICON_FILE%" (
    echo [ERROR] Khong tim thay icon file!
    echo [PATH] %CD%\%ICON_FILE%
    echo.
    pause
    exit /b 1
)

echo [SUCCESS] Tim thay icon file: %ICON_FILE%

:: Create output directory
if not exist "output" mkdir output

:: Set variables for WiX
set "WIX_SOURCE_DIR=%CD%\.."
set "WIX_OUTPUT_DIR=%CD%\output"

echo.
echo [BUILD] Bat dau build MSI installer...
echo [SOURCE] %WIX_SOURCE_DIR%
echo [OUTPUT] %WIX_OUTPUT_DIR%
echo.

:: Step 1: Compile WiX source to object file
echo [STEP 1] Compile WiX source (.wxs -> .wixobj)...
"%CANDLE_EXE%" -dSourceDir="%WIX_SOURCE_DIR%" -out "%WIX_OUTPUT_DIR%\AutoTrans.wixobj" AutoTrans.wxs

if errorlevel 1 (
    echo [ERROR] Candle compilation failed!
    echo.
    pause
    exit /b 1
)

echo [SUCCESS] Candle compilation completed!

:: Step 2: Link object file to MSI
echo [STEP 2] Link object file (.wixobj -> .msi)...
"%LIGHT_EXE%" -ext WixUIExtension -out "%WIX_OUTPUT_DIR%\AutoTransSetup.msi" "%WIX_OUTPUT_DIR%\AutoTrans.wixobj"

if errorlevel 1 (
    echo [ERROR] Light linking failed!
    echo.
    pause
    exit /b 1
)

echo [SUCCESS] Light linking completed!

:: Check if MSI was created
if not exist "%WIX_OUTPUT_DIR%\AutoTransSetup.msi" (
    echo [ERROR] MSI file was not created!
    echo.
    pause
    exit /b 1
)

:: Get file size
for %%A in ("%WIX_OUTPUT_DIR%\AutoTransSetup.msi") do set "MSI_SIZE=%%~zA"
set /a MSI_SIZE_MB=!MSI_SIZE! / 1024 / 1024

echo.
echo ===================================================
echo =        MSI INSTALLER BUILD THANH CONG!        =
echo ===================================================
echo [SUCCESS] MSI installer da duoc tao tai:
echo [PATH] %WIX_OUTPUT_DIR%\AutoTransSetup.msi
echo [SIZE] ~!MSI_SIZE_MB!MB
echo.
echo [FEATURES] Installer bao gom:
echo - Cai dat vao: C:\Program Files\AutoTrans\
echo - Start Menu shortcut: "AutoTrans"
echo - Desktop shortcut (optional)
echo - Quick Launch shortcut (optional)
echo - Auto-start with Windows (optional)
echo - Add/Remove Programs entry
echo - Proper uninstall support
echo.
echo [DEPLOY] Huong dan deploy:
echo 1. Copy AutoTransSetup.msi den may khac
echo 2. Double-click de chay installer
echo 3. Follow wizard de cai dat
echo 4. App se xuat hien trong Start Menu
echo.
echo [TEST] Test installer:
echo 1. Double-click AutoTransSetup.msi
echo 2. Chon cac optional features
echo 3. Click Install
echo 4. Kiem tra Start Menu va Desktop
echo.

:: Ask if user wants to test the installer
set /p test_choice="Ban co muon test installer ngay khong? (y/n): "
if /i "%test_choice%"=="y" (
    echo [TEST] Dang mo installer...
    start "" "%WIX_OUTPUT_DIR%\AutoTransSetup.msi"
)

echo [DONE] MSI Installer build completed!
pause
