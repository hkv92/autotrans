@echo off
cls
echo =========================================
echo   AutoTrans - Test with Full Logs
echo =========================================
echo.
echo INSTRUCTIONS:
echo   1. App will start
echo   2. Press F12 to open DevTools Console
echo   3. Copy text: "Hello world"
echo   4. Press: Ctrl + Shift + Y
echo   5. Close app when done
echo.
echo All logs will be saved to: test-log.txt
echo =========================================
echo.

cd /d "%~dp0"

REM Kill existing process
echo Killing existing app process...
taskkill /F /IM tauri-app.exe >nul 2>&1
timeout /t 1 /nobreak >nul
echo.

REM Clean old log
if exist test-log.txt del test-log.txt

echo ========================================= > test-log.txt
echo AutoTrans Test Log >> test-log.txt
echo Start Time: %date% %time% >> test-log.txt
echo ========================================= >> test-log.txt
echo. >> test-log.txt

set RUST_LOG=debug
set RUST_BACKTRACE=full

echo [INFO] Starting dev server... >> test-log.txt
echo. >> test-log.txt

REM Run dev mode and capture all output
pnpm tauri dev >> test-log.txt 2>&1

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
echo Next: Tell AI to read the log file
echo =========================================
pause
