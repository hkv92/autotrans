@echo off
cls
echo =========================================
echo   AutoTrans - Development Mode
echo =========================================
echo.
echo FEATURES:
echo   - Hot reload (auto refresh on code change)
echo   - React DevTools (F12)
echo   - Real-time logs
echo   - Fast build (no optimization)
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

pnpm tauri dev
