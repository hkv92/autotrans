@echo off
cls
echo =========================================
echo   AutoTrans - CLEAN REBUILD
echo =========================================
echo.

cd /d "%~dp0"

echo [1/4] Killing existing processes...
taskkill /F /IM AutoTrans.exe >nul 2>&1
taskkill /F /IM tauri-app.exe >nul 2>&1
taskkill /F /IM node.exe >nul 2>&1
REM Kill process on port 1424 (Vite dev server)
for /f "tokens=5" %%a in ('netstat -ano ^| findstr :1424 ^| findstr LISTENING') do taskkill /F /PID %%a >nul 2>&1
timeout /t 2 /nobreak >nul

echo [2/4] Cleaning dist folder...
if exist dist rmdir /s /q dist
echo     dist/ deleted

echo [3/4] Building frontend...
call pnpm run build
if errorlevel 1 (
    echo.
    echo ❌ Frontend build FAILED
    pause
    exit /b 1
)
echo     ✅ Frontend built

echo [4/4] Building backend...
cd src-tauri
cargo build
if errorlevel 1 (
    echo.
    echo ❌ Backend build FAILED
    pause
    exit /b 1
)
echo     ✅ Backend built

cd ..
echo.
echo =========================================
echo   ✅ CLEAN REBUILD COMPLETED
echo =========================================
echo.
echo [5/5] Starting dev mode...
timeout /t 2 /nobreak >nul

set RUST_LOG=info
set RUST_BACKTRACE=1

echo.
echo =========================================
echo   🚀 STARTING APP IN DEV MODE
echo =========================================
echo.
echo Press Ctrl+C to stop
echo.

pnpm tauri dev
