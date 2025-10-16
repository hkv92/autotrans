@echo off
cd /d "%~dp0"

echo ========================================
echo Google Sheets API Test Script
echo ========================================
echo.
echo Current directory: %CD%
echo.

echo Checking for dotnet-script...
where dotnet-script >nul 2>&1
if %errorlevel% neq 0 (
    echo dotnet-script not found!
    echo Installing dotnet-script...
    dotnet tool install -g dotnet-script
    echo dotnet-script installed successfully
    echo.
    echo Please close and reopen terminal, or add to PATH:
    echo %USERPROFILE%\.dotnet\tools
    echo.
    echo Then run this script again.
    pause
    exit /b 0
)

echo dotnet-script found
echo.
echo Running Google Sheets test...
echo ----------------------------------------
"%USERPROFILE%\.dotnet\tools\dotnet-script.exe" TestGoogleSheets.csx
if %errorlevel% neq 0 (
    echo.
    echo Failed to run dotnet-script. Trying with 'dotnet script'...
    dotnet script TestGoogleSheets.csx
)
echo ----------------------------------------
echo.

if %errorlevel% equ 0 (
    echo Test completed successfully
) else (
    echo Test failed with error code: %errorlevel%
)

echo.
pause
