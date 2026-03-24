@echo off
REM ===================================================
REM Build Dev Script for AutoTrans (Tauri Dev Mode)
REM Build Rust backend + Run dev mode with hot reload
REM ===================================================

echo.
echo [Build Dev Mode - AutoTrans]
echo.

echo [1/3] Killing existing AutoTrans process...
powershell -Command "Get-Process AutoTrans -ErrorAction SilentlyContinue | Stop-Process -Force"
powershell -Command "Get-Process 'node','cargo','rustc' -ErrorAction SilentlyContinue | Where-Object {$_.MainWindowTitle -eq ''} | Stop-Process -Force"
echo      Waiting for OS to release resources...
timeout /t 2 /nobreak >nul
echo      Done

echo.
echo [2/3] Building Rust backend...
cd "%~dp0src-tauri"
cargo build
if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Build failed! Check errors above.
    pause
    exit /b 1
)

echo.
echo [3/3] Starting dev mode...
cd "%~dp0"
echo      - Frontend: Vite dev server (auto-reload)
echo      - Backend: Built and running
echo      - Logs: Terminal output + file
echo.
echo      Press Ctrl+C to stop
echo.

npm run tauri dev
