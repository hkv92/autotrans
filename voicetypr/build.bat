@echo off
REM ===================================================================
REM VoiceTypr - Development Mode (Console must stay open)
REM ===================================================================

REM Set environment variables
set VULKAN_SDK=C:\VulkanSDK\1.4.328.1
set PATH=C:\Program Files\CMake\bin;C:\Program Files\LLVM\bin;%USERPROFILE%\.cargo\bin;%PATH%

REM Change to project directory
cd /d "%~dp0"

echo.
echo ============================================
echo   VoiceTypr - Development Mode
echo ============================================
echo.
echo Starting development server...
echo.
echo IMPORTANT: Do NOT close this console!
echo - Console shows logs and errors
echo - App will close if you close console
echo - Press Ctrl+C to stop dev server
echo.
echo For standalone app (can close console):
echo   Run: build-release.bat
echo.

pnpm tauri dev
