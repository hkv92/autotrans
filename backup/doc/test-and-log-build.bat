@echo off
cls
echo =========================================
echo   AutoTrans - Test DEBUG Build + Logs
echo =========================================
echo.

cd /d "%~dp0"

REM Kill existing process first
echo Killing existing app process...
taskkill /F /IM tauri-app.exe >nul 2>&1
timeout /t 1 /nobreak >nul
echo.

REM Check if debug build exists
if not exist "src-tauri\target\debug\tauri-app.exe" (
    echo [!] Debug build not found.
    echo.
    choice /C YN /M "Build now? (takes 2-5 min)"
    if errorlevel 2 goto END
    if errorlevel 1 goto BUILD
) else (
    goto RUN
)

:BUILD
echo.
echo Building debug version...
call pnpm tauri build --debug
if errorlevel 1 (
    echo.
    echo [ERROR] Build failed!
    pause
    exit /b 1
)
echo [OK] Build complete!
echo.

:RUN
REM Clean old log
if exist test-log.txt del test-log.txt

echo ========================================= > test-log.txt
echo AutoTrans Debug Test Log >> test-log.txt
echo Start Time: %date% %time% >> test-log.txt
echo ========================================= >> test-log.txt
echo. >> test-log.txt

echo.
echo INSTRUCTIONS:
echo   1. App starting...
echo   2. Copy text: "Hello world"
echo   3. Press: Ctrl + Shift + Y
echo   4. Wait 2-3 seconds
echo   5. Close app
echo.
echo All logs saved to: test-log.txt
echo =========================================
echo.

set RUST_LOG=debug
set RUST_BACKTRACE=full

"%~dp0src-tauri\target\debug\tauri-app.exe" >> test-log.txt 2>&1

echo. >> test-log.txt
echo ========================================= >> test-log.txt
echo End Time: %date% %time% >> test-log.txt
echo ========================================= >> test-log.txt

echo.
echo =========================================
echo Test completed!
echo.
echo Logs saved to: test-log.txt
echo.
echo Next: Tell AI "đọc test-log.txt"
echo =========================================

:END
pause
