@echo off
setlocal enabledelayedexpansion

echo ===================================================
echo =         AUTOTRANS MODERN BUILD SYSTEM         =
echo ===================================================

:: Kill existing processes
echo [KILL] Stopping existing AutoTrans processes...
taskkill /f /im AutoTrans.exe 2>nul

:: Clean logs
echo [CLEAN] Cleaning old logs...
if exist "Logs\*.log" del /q "Logs\*.log" 2>nul
if not exist "Logs" mkdir "Logs"

:: Clean build artifacts
echo [CLEAN] Cleaning build artifacts...
if exist "bin" rmdir /s /q "bin" 2>nul
if exist "obj" rmdir /s /q "obj" 2>nul
for /d %%d in (src\*) do (
    if exist "%%d\bin" rmdir /s /q "%%d\bin" 2>nul
    if exist "%%d\obj" rmdir /s /q "%%d\obj" 2>nul
)

:: Restore packages
echo [RESTORE] Restoring NuGet packages...
dotnet restore AutoTrans.csproj

:: Verify critical packages
echo [VERIFY] Verifying packages...
if not exist "obj\project.assets.json" (
    echo [ERROR] Package restore failed
    pause
    exit /b 1
)

:: Build with optimizations
echo [BUILD] Building AutoTrans Modern...
echo [BUILD] Target: RAM optimized ^(~20MB^)
echo [BUILD] Architecture: Clean Architecture + MVVM
echo [BUILD] Framework: .NET 8.0

echo [BUILD] Starting build and logging to Logs\build.log...
dotnet build AutoTrans.csproj --configuration Release --verbosity normal > "Logs\build.log" 2>&1

:: Check build result
if %ERRORLEVEL% equ 0 (
    echo [SUCCESS] Build completed successfully!
    echo [INFO] Executable: bin\Release\net8.0-windows\AutoTrans.exe
    
    :: Check if executable exists
    if exist "bin\Release\net8.0-windows\AutoTrans.exe" (
        echo [READY] AutoTrans Modern is ready to run
        echo [RAM] Expected usage: ~20MB
        echo [ARCH] Clean Architecture with lazy loading
    ) else (
        echo [WARNING] Executable not found, check build.log
    )
) else (
    echo [ERROR] Build failed! Check Logs\build.log for details
    echo [SUGGEST] Common issues:
    echo   - Missing dependencies
    echo   - Compilation errors
    echo   - Project reference issues
)

echo ===================================================
echo =              BUILD COMPLETED                   =
echo ===================================================

:: Optional: Start the application
:: echo [START] Starting AutoTrans Modern...
:: start "" "bin\Release\net8.0-windows\AutoTrans.exe"

pause
