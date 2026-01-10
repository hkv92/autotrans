@echo off
cls
echo =========================================
echo   AutoTrans - Run with LOG FILE
echo =========================================
echo.

cd /d "%~dp0"

REM Kill existing process
echo Killing existing app process...
taskkill /F /IM tauri-app.exe >nul 2>&1
timeout /t 1 /nobreak >nul
echo.

REM Determine which build exists
set APP_PATH=
if exist "src-tauri\target\release\tauri-app.exe" (
    set APP_PATH=src-tauri\target\release\tauri-app.exe
    echo Using: RELEASE build
) else if exist "src-tauri\target\debug\tauri-app.exe" (
    set APP_PATH=src-tauri\target\debug\tauri-app.exe
    echo Using: DEBUG build
) else (
    echo [ERROR] No build found!
    echo.
    echo Please run one of:
    echo   - build.bat (release)
    echo   - build-debug.bat (debug)
    echo.
    pause
    exit /b 1
)

echo Output: app.log (in current folder)
echo -----------------------------------------
echo.

set RUST_LOG=debug
set RUST_BACKTRACE=full

echo [%date% %time%] Starting AutoTrans... > app.log
echo. >> app.log

"%APP_PATH%" > app.log 2>&1

echo.
echo =========================================
echo Logs saved to: app.log
echo.
type app.log
pause
