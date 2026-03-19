@echo off
chcp 65001 >nul
title Build Dev - Handy

echo ========================================
echo    Build Dev - Handy
echo ========================================
echo.

:: Kill app + background processes
echo [1/3] Dang tat app neu dang chay...
powershell -Command "Get-Process Handy -EA SilentlyContinue | Stop-Process -Force"
powershell -Command "Get-Process 'node','cargo','rustc' -EA SilentlyContinue | Where-Object {$_.MainWindowTitle -eq ''} | Stop-Process -Force"
timeout /t 2 >nul

:: Build Rust backend
echo.
echo [2/3] Dang build Rust backend...
cd /d "%~dp0src-tauri"
cargo build
if %errorlevel% neq 0 (
    echo.
    echo ========================================
    echo    BUILD THAT BAI!
    echo ========================================
    echo Kiem tra loi phia tren.
    pause
    exit /b 1
)

:: Start dev mode
echo.
echo [3/3] Khoi dong dev mode...
cd /d "%~dp0"
echo      - Frontend: Vite dev server (hot reload)
echo      - Backend: Rust debug build
echo      - Log file: %LOCALAPPDATA%\com.pais.handy\logs\handy.log
echo.
echo      Nhan Ctrl+C de dung
echo.

npm run tauri dev
