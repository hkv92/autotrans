@echo off
cls
echo =========================================
echo      AutoTrans - Build and Run
echo =========================================
echo.

cd /d "%~dp0"

REM Kill existing process to prevent file lock
echo Killing existing app process...
taskkill /F /IM tauri-app.exe >nul 2>&1
timeout /t 1 /nobreak >nul
echo.

REM Check if already built
if exist "src-tauri\target\release\tauri-app.exe" (
    echo [!] Found existing build.
    echo.
    choice /C YN /M "Do you want to rebuild? (Y=Yes, N=Run existing)"
    if errorlevel 2 goto RUN
    if errorlevel 1 goto BUILD
) else (
    goto BUILD
)

:BUILD
echo.
echo [1/2] Validating frontend build...
echo -----------------------------------------
if not exist "dist\index.html" (
    echo [WARN] Frontend not built, building now...
    call pnpm build
    if errorlevel 1 (
        echo [ERROR] Frontend build failed!
        pause
        exit /b 1
    )
)
if not exist "dist\popup-simple.html" (
    echo [ERROR] popup-simple.html missing!
    pause
    exit /b 1
)
if not exist "dist\lucide.min.js" (
    echo [ERROR] lucide.min.js missing!
    pause
    exit /b 1
)
echo [OK] All assets present
echo.

echo [2/2] Building production release...
echo -----------------------------------------
echo This may take 5-10 minutes first time.
echo.
call pnpm tauri build --no-bundle
if errorlevel 1 (
    echo.
    echo [ERROR] Build failed!
    pause
    exit /b 1
)
echo.
echo [OK] Build complete!
echo.

:RUN
echo [2/2] Starting AutoTrans...
echo -----------------------------------------
echo.
set RUST_LOG=info
start "" "%~dp0src-tauri\target\release\tauri-app.exe"

echo.
echo AutoTrans is running!
echo -----------------------------------------
echo.
echo HOW TO TEST:
echo   1. Copy text: "Hello world"
echo   2. Press: Ctrl + Shift + T
echo   3. Popup should appear with translation
echo.
echo Close this window anytime.
echo =========================================
pause
