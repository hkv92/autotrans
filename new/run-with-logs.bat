@echo off
cls
echo =========================================
echo   AutoTrans - Production with Logs
echo =========================================
echo.

cd /d "%~dp0"

REM Kill existing process
echo Killing existing app process...
taskkill /F /IM tauri-app.exe >nul 2>&1
timeout /t 1 /nobreak >nul
echo.

REM Check if built
if not exist "src-tauri\target\release\tauri-app.exe" (
    echo [ERROR] App not built yet!
    echo Please run build.bat first.
    pause
    exit /b 1
)

echo Starting AutoTrans with logs...
echo -----------------------------------------
echo.
echo TEST: Copy text and press Ctrl+Shift+T
echo.
echo LOGS:
echo =========================================
echo.

set RUST_LOG=info
set RUST_BACKTRACE=1

"%~dp0src-tauri\target\release\tauri-app.exe"

echo.
echo =========================================
pause
