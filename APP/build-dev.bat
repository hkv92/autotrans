@echo off
chcp 65001 >nul
title Build Dev - AutoTrans

echo ========================================
echo    Build Dev - AutoTrans
echo ========================================
echo.

:: Kill app and related processes
echo [1/3] Dang tat app neu dang chay...
taskkill /F /IM tauri-app.exe /T 2>nul
:: Chỉ kill node đang giữ port 1426 (Vite dev server), không kill tất cả node
for /f "tokens=5" %%a in ('netstat -aon ^| findstr ":1426 " 2^>nul') do taskkill /F /PID %%a 2>nul
timeout /t 2 >nul

:: Build Rust backend
echo.
echo [2/3] Building Rust backend...
cd /d "%~dp0\src-tauri"
cargo build
if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Build failed! Check errors above.
    pause
    exit /b 1
)

:: Start dev mode
echo.
echo [3/3] Starting dev mode...
cd /d "%~dp0"
if not exist "node_modules" (
    echo      Chua co node_modules, dang chay npm install...
    call npm install
)
echo      - Frontend: Vite dev server (auto-reload)
echo      - Backend: Built and running
echo.
echo      Press Ctrl+C to stop
echo.

call npm run tauri dev
pause
