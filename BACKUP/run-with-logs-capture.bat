@echo off
echo ========================================
echo AutoTrans Debug - Running with logs capture
echo ========================================
echo.
echo Press Ctrl+C to stop and view logs
echo.

set LOG_FILE=debug-test-%date:~-4%%date:~-7,2%%date:~-10,2%-%time:~0,2%%time:~3,2%%time:~6,2%.log
set LOG_FILE=%LOG_FILE: =0%

echo Starting app and capturing logs to: %LOG_FILE%
echo.

cd /d "%~dp0"
set RUST_LOG=info
"%~dp0src-tauri\target\debug\tauri-app.exe" > "%LOG_FILE%" 2>&1

echo.
echo ========================================
echo App closed. Opening log file...
echo ========================================
notepad "%LOG_FILE%"
