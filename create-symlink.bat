@echo off
color f0
net session >nul 2>&1
if %errorlevel% neq 0 (
    powershell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)
cd /d "%~dp0"

echo === Tao symlink SPEC ===
if exist "SPEC" (
    echo [OK] SPEC da ton tai, bo qua
) else (
    mklink /D "SPEC" "C:\Users\hokha\Desktop\SPEC"
    if %errorlevel% equ 0 (echo [OK] SPEC da tao) else (echo [FAIL] Khong tao duoc SPEC)
)

:loop
echo.
set "target="
set /p "target=Nhap duong dan thu muc can link (Enter de thoat): "
if "%target%"=="" goto done
set "target=%target:"=%"

for %%I in ("%target%") do set "linkname=%%~nxI"
if exist "%linkname%" (
    echo [SKIP] %linkname% da ton tai
) else (
    mklink /D "%linkname%" "%target%"
    if %errorlevel% equ 0 (echo [OK] %linkname% -> %target%) else (echo [FAIL] Khong tao duoc %linkname%)
)
goto loop

:done
echo.
echo Xong. Nhan phim bat ky de dong...
pause >nul