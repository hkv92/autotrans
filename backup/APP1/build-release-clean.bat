@echo off
chcp 65001 >nul
title Build Release (Clean) - Handy

echo ========================================
echo    Build Release (Clean) - Handy
echo ========================================
echo.

:: Kill app + background processes
echo [1/4] Dang tat app neu dang chay...
powershell -Command "Get-Process Handy -EA SilentlyContinue | Stop-Process -Force"
powershell -Command "Get-Process 'node','cargo','rustc' -EA SilentlyContinue | Where-Object {$_.MainWindowTitle -eq ''} | Stop-Process -Force"
timeout /t 2 >nul

:: Clean build cache
echo.
echo [2/4] Dang xoa build cache (cargo clean)...
echo       Buoc nay mat vai phut lan dau...
echo.
cd /d "%~dp0\src-tauri"
cargo clean
cd /d "%~dp0"
echo.
echo       Da xoa xong build cache.

:: Build release
echo.
echo [3/4] Dang build release (tu dau)...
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
echo [4/4] Hoan tat.
echo.


