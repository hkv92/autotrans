@echo off
cls
echo =========================================
echo   AutoTrans - Build DEBUG Version
echo =========================================
echo.
echo Building with debug symbols...
echo This is FASTER than release build.
echo.
echo =========================================
echo.

cd /d "%~dp0"

REM Kill existing process to prevent file lock
echo Killing existing app process...
taskkill /F /IM tauri-app.exe >nul 2>&1
timeout /t 1 /nobreak >nul
echo.

echo [1/2] Building debug version...
echo -----------------------------------------
call pnpm tauri build --debug
if errorlevel 1 (
    echo.
    echo [ERROR] Build failed!
    echo Check errors above.
    pause
    exit /b 1
)

echo.
echo [OK] Build complete!
echo.
echo [2/2] Starting app with debug logs...
echo -----------------------------------------
echo.

set RUST_LOG=debug
set RUST_BACKTRACE=full

start "" "%~dp0src-tauri\target\debug\tauri-app.exe"

echo.
echo App is running with debug logs!
echo =========================================
pause
