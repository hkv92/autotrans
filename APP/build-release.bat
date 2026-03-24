@echo off
cls
echo =========================================
echo   AutoTrans - Build Installer
echo =========================================
echo.

cd /d "%~dp0"

REM Kill existing process to prevent file lock
echo Killing existing app process...
taskkill /F /IM AutoTrans.exe >nul 2>&1
taskkill /F /IM tauri-app.exe >nul 2>&1
taskkill /F /IM node.exe >nul 2>&1
REM Kill process on port 1424 (Vite dev server)
for /f "tokens=5" %%a in ('netstat -ano ^| findstr :1424 ^| findstr LISTENING') do taskkill /F /PID %%a >nul 2>&1
timeout /t 2 /nobreak >nul
echo.

echo [1/3] Building frontend...
echo -----------------------------------------
call pnpm build
if errorlevel 1 (
    echo [ERROR] Frontend build failed!
    pause
    exit /b 1
)
echo [OK] Frontend built
echo.

echo [2/3] Building Tauri app with installer...
echo -----------------------------------------
echo This may take 5-10 minutes first time.
echo Creating NSIS .exe installer...
echo.
call pnpm tauri build
if errorlevel 1 (
    echo.
    echo [ERROR] Build failed!
    pause
    exit /b 1
)
echo.
echo [OK] Build complete!
echo.

echo [3/3] Locating installer files...
echo -----------------------------------------
if exist "src-tauri\target\release\bundle\nsis\*.exe" (
    echo [OK] Found NSIS installer:
    dir /b "src-tauri\target\release\bundle\nsis\*.exe"
    echo.
    echo Location: %~dp0src-tauri\target\release\bundle\nsis\
) else (
    echo [ERROR] Installer not found!
)
echo.
echo =========================================
echo Build complete! Installer ready at:
echo bundle\nsis\*.exe
echo =========================================
pause
