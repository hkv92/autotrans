@echo off
chcp 65001 >nul
title Build Release - Handy

echo ========================================
echo    Build Release - Handy
echo ========================================
echo.

:: Kill app + background processes
echo [1/3] Dang tat app neu dang chay...
powershell -Command "Get-Process Handy -EA SilentlyContinue | Stop-Process -Force"
powershell -Command "Get-Process 'node','cargo','rustc' -EA SilentlyContinue | Where-Object {$_.MainWindowTitle -eq ''} | Stop-Process -Force"
timeout /t 2 >nul

:: Build release
echo.
echo [2/3] Dang build release...
echo       Buoc nay mat 5-15 phut...
echo.
cd /d "%~dp0"
call npm run tauri build

:: Check result
echo.
if %ERRORLEVEL% EQU 0 (
    echo ========================================
    echo    BUILD THANH CONG!
    echo ========================================
    echo.
    echo File installer:
    echo   src-tauri\target\release\bundle\nsis\
    echo.
    explorer "src-tauri\target\release\bundle\nsis"
) else (
    echo ========================================
    echo    BUILD THAT BAI!
    echo ========================================
    echo.
    echo Kiem tra loi phia tren.
)

echo.
echo [3/3] Hoan tat.
echo.

