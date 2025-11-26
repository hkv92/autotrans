@echo off
cls
echo =========================================
echo   AutoTrans - TEST with Console Logs
echo =========================================
echo.
echo INSTRUCTIONS:
echo   1. App will start (Settings window opens)
echo   2. Copy text: "Hello world"
echo   3. Press: Ctrl + Shift + T
echo   4. Watch logs below
echo   5. Check if popup opens
echo.
echo =========================================
echo.

cd /d "%~dp0"

REM Kill existing process
echo Killing existing app process...
taskkill /F /IM tauri-app.exe >nul 2>&1
timeout /t 1 /nobreak >nul
echo.

set RUST_LOG=info
set RUST_BACKTRACE=1

"%~dp0src-tauri\target\release\tauri-app.exe"

pause
