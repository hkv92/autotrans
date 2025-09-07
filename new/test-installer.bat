@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

echo.
echo ===================================================
echo =         TEST INSTALLER BUILD                  =
echo ===================================================
echo.

:: Check if Release EXE exists
if not exist "publish\autoTrans.exe" (
    echo [ERROR] Khong tim thay publish\autoTrans.exe
    echo [INFO] Chay build.bat va chon option 2 truoc
    pause
    exit /b 1
)

echo [SUCCESS] Tim thay Release EXE: publish\autoTrans.exe

:: Check WiX Toolset
set WIX_PATH=C:\Program Files (x86)\WiX Toolset v3.11\bin
set CANDLE_EXE=%WIX_PATH%\candle.exe
set LIGHT_EXE=%WIX_PATH%\light.exe

if not exist "%CANDLE_EXE%" (
    echo [ERROR] WiX Toolset khong duoc cai dat!
    echo [PATH] Khong tim thay: "%CANDLE_EXE%"
    pause
    exit /b 1
)

echo [SUCCESS] WiX Toolset da san sang!

:: Test build installer
echo [TEST] Thu build installer...
cd installer
if not exist "output" mkdir output

echo [STEP 1] Compile WiX source...
"%CANDLE_EXE%" -dSourceDir="%CD%\.." -out "output\AutoTrans.wixobj" AutoTrans.wxs

if errorlevel 1 (
    echo [ERROR] Candle compilation failed!
    cd ..
    pause
    exit /b 1
)

echo [STEP 2] Link to MSI...
"%LIGHT_EXE%" -ext WixUIExtension -out "output\AutoTransSetup.msi" "output\AutoTrans.wixobj"

if errorlevel 1 (
    echo [ERROR] Light linking failed!
    cd ..
    pause
    exit /b 1
)

cd ..

if exist "installer\output\AutoTransSetup.msi" (
    echo.
    echo ===================================================
    echo =        TEST INSTALLER THANH CONG!             =
    echo ===================================================
    echo [SUCCESS] MSI installer da duoc tao tai:
    echo [PATH] %CD%\installer\output\AutoTransSetup.msi
    echo.
	pause
) else (
    echo [ERROR] MSI file khong duoc tao!
	pause
)

pause
