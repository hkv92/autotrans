@echo off
cls
echo =========================================
echo   AutoTrans - Run DEBUG with Logs
echo =========================================
echo.

cd /d "%~dp0"

REM Kill existing process
echo Killing existing app process...
taskkill /F /IM tauri-app.exe >nul 2>&1
timeout /t 1 /nobreak >nul
echo.

REM Check if debug build exists
if not exist "src-tauri\target\debug\tauri-app.exe" (
    echo [ERROR] Debug build not found!
    echo.
    echo Please run: build-debug.bat first
    echo.
    pause
    exit /b 1
)

echo Starting debug app with full logs...
echo -----------------------------------------
echo.
echo RUST_LOG=debug (all debug messages)
echo RUST_BACKTRACE=full (detailed errors)
echo.
echo TEST: Copy text and press Ctrl+Shift+T
echo.
echo LOGS:
echo =========================================
echo.

set RUST_LOG=debug
set RUST_BACKTRACE=full

"%~dp0src-tauri\target\debug\tauri-app.exe"

echo.
echo =========================================
pause
