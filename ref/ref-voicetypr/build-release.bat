@echo off
REM ===================================================================
REM VoiceTypr - Production Build (Standalone EXE)
REM Creates independent executable that runs without console
REM ===================================================================

REM Set environment variables
set VULKAN_SDK=C:\VulkanSDK\1.4.328.1
set PATH=C:\Program Files\CMake\bin;C:\Program Files\LLVM\bin;%USERPROFILE%\.cargo\bin;%PATH%

REM Change to project directory
cd /d "%~dp0"

echo.
echo ============================================
echo   VoiceTypr - Production Build
echo ============================================
echo.
echo Creating standalone executable...
echo This will take 5-10 minutes.
echo.
echo [1/3] Building frontend...
call pnpm build
if errorlevel 1 (
    echo ERROR: Frontend build failed!
    pause
    exit /b 1
)

echo.
echo [2/3] Building Rust backend...
call pnpm tauri build --bundles nsis
if errorlevel 1 (
    echo ERROR: Backend build failed!
    pause
    exit /b 1
)

echo.
echo [3/3] Build complete!
echo.
echo ============================================
echo   SUCCESS!
echo ============================================
echo.
echo Standalone app created at:
echo   src-tauri\target\release\voicetypr.exe
echo.
echo Installer created at:
echo   src-tauri\target\release\bundle\nsis\
echo.
echo You can now:
echo 1. Run voicetypr.exe directly (no console needed)
echo 2. Install using the NSIS installer
echo.
pause

REM Ask if user wants to run the app now
set /p RUNAPP="Run VoiceTypr now? (Y/N): "
if /i "%RUNAPP%"=="Y" (
    echo.
    echo Launching VoiceTypr...
    start "" "src-tauri\target\release\voicetypr.exe"
    echo.
    echo App launched! You can close this console safely.
    timeout /t 3
)
