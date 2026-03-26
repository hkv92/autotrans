@echo off
chcp 65001 >nul
title Build Release (Clean) - AutoTrans

echo ========================================
echo    Build Release (Clean) - AutoTrans
echo ========================================
echo.

:: Kill app if running
echo [1/4] Dang tat app neu dang chay...
taskkill /F /IM tauri-app.exe 2>nul
timeout /t 1 >nul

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
call pnpm run tauri build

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
    :: Open output folder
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
