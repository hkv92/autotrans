@echo off
REM ===================================================================
REM VoiceTypr - Run Production Build
REM Runs the standalone executable (must build first)
REM ===================================================================

cd /d "%~dp0"

if exist "src-tauri\target\release\voicetypr.exe" (
    echo Launching VoiceTypr production build...
    echo.
    start "" "src-tauri\target\release\voicetypr.exe"
    echo App launched! You can close this console.
    timeout /t 2
) else (
    echo.
    echo ============================================
    echo   Production build not found!
    echo ============================================
    echo.
    echo Please build first using: build-release.bat
    echo.
    pause
)
