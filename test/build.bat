@echo off
setlocal enabledelayedexpansion
chcp 65001 >nul
echo ===================================================
echo =         TEXT REPLACE TESTER BUILD SYSTEM      =
echo ===================================================

:: Kill running processes
echo [KILL] Stopping TextReplaceTester processes...
taskkill /f /im TextReplaceTester.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
:: Wait for processes to close
ping -n 2 127.0.0.1 >nul

:: Clean old log files
echo [CLEAN] Removing old log files...
if exist "logs\build.log" del "logs\build.log" >nul 2>&1
if exist "logs\test.log" del "logs\test.log" >nul 2>&1

:: Clean WPF temp files
echo [CLEAN] Removing WPF temp files...
for %%f in (TextReplaceTester_*_wpftmp.csproj) do (
    if exist "%%f" (
        echo [CLEAN] Removing temp file: %%f
        del "%%f" >nul 2>&1
    )
)

:: Clean old build
echo [CLEAN] Cleaning old build...
dotnet clean --verbosity quiet

:: Clear NuGet cache
echo [CACHE] Clearing NuGet cache...
dotnet nuget locals all --clear >nul 2>&1

:: Restore NuGet packages
echo [RESTORE] Restoring NuGet packages...
dotnet restore --verbosity minimal
if errorlevel 1 (
    echo [ERROR] NuGet restore failed!
    exit /b 1
)

echo.
echo [BUILD] Building Text Replace Tester...
echo [BUILD] Target: Debug configuration for better debugging
echo [BUILD] Framework: .NET 8.0
echo.

:: Build project and create log file
echo [BUILD] Starting build and logging to logs/build.log...
if not exist logs mkdir logs
chcp 1258 >nul
powershell "dotnet build --configuration Debug --verbosity minimal 2>&1 | Tee-Object -FilePath logs/build.log"
chcp 65001 >nul
if errorlevel 1 (
    echo.
    echo ===================================================
    echo =              BUILD FAILED                      =
    echo ===================================================
    echo [ERROR] Build failed. Check logs/build.log
    exit /b 1
)

:: Check if executable exists
set "EXE_PATH=bin\Debug\net8.0-windows\TextReplaceTester.exe"
if not exist "%EXE_PATH%" (
    echo [ERROR] Cannot find TextReplaceTester.exe!
    exit /b 1
)

echo.
echo ===================================================
echo =       BUILD SUCCESSFUL!                        =
echo ===================================================
echo [SUCCESS] Text Replace Tester built at:
echo [PATH] %CD%\%EXE_PATH%

echo.
echo ===================================================
echo =       TEXT REPLACE TESTER READY!               =
echo ===================================================
echo.
echo [TEST] How to test Text Selection Logic:
echo 1. App will open with debug UI
echo 2. Open Notepad and select text
echo 3. Click "Detect Selection" to test detection
echo 4. Check logs/test.log for detailed debugging
echo.

:: Run app and close console
echo [RUN] Starting Text Replace Tester...
echo [INFO] App will run in background, console will close
echo [INFO] To view logs, check file logs/test.log
echo.

start "" "%EXE_PATH%"
echo [DONE] Console closing. App running in background.
echo [INFO] Check logs/test.log for debugging information.
exit
