@echo off
echo AUTOTRANS WINUI 3 BUILD
echo.

:: Kill running processes
taskkill /f /im autoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1

:: Clean and restore
echo Cleaning...
dotnet clean --verbosity quiet >nul 2>&1
echo Restoring packages...
dotnet restore --verbosity minimal >nul 2>&1

:: Build WinUI 3 with self-contained
echo Building WinUI 3 Debug...
dotnet build autoTrans.csproj --configuration Debug --runtime win-x64

if errorlevel 1 (
    echo BUILD FAILED!
    pause
    exit /b 1
)

:: Check executable exists
set "EXE_PATH=bin\Debug\net8.0-windows10.0.19041.0\win-x64\autoTrans.exe"
if not exist "%EXE_PATH%" (
    echo Executable not found!
    pause
    exit /b 1
)

echo BUILD SUCCESS!
echo Running WinUI 3 app...
start "" "%EXE_PATH%"
echo App started. Console closing.
