@echo off
:: Tu dong chay voi quyen quan tri
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo @echo off > "%temp%\admin_restart.bat"
    echo cd /d "%~dp0" >> "%temp%\admin_restart.bat"
    echo "%~f0" >> "%temp%\admin_restart.bat"
    echo del "%%temp%%\admin_restart.bat" >> "%temp%\admin_restart.bat"
    powershell -Command "Start-Process '%temp%\admin_restart.bat' -Verb RunAs"
    exit
)

setlocal enabledelayedexpansion
title KIEM TRA PYTHON ENVIRONMENT
chcp 65001 >nul
color f0

echo ===================================================
echo =            KIEM TRA PYTHON INSTALLATION       =
echo ===================================================

:: Kiem tra Python da cai dat chua
echo DANG KIEM TRA PYTHON...
python --version >nul 2>&1
if errorlevel 1 (
    echo [LOI] Python chua duoc cai dat
    echo [INFO] Dang mo trang tai Python...
    start "" "https://www.python.org/downloads/"
    echo.
    echo Luu y: Khi cai dat Python, hay chon:
    echo       - Add Python to PATH "[BAT BUOC]"
    echo       - Install for all users "[Khuyến nghị]"
    echo       - Phien ban 3.11 hoac 3.12 "[KHONG dung 3.13]"
    echo.
    echo Chay lai script sau khi cai dat xong!
    goto :end_script
)

:: Lay thong tin Python version
for /f "tokens=*" %%a in ('python --version 2^>^&1') do (
    set "PYTHON_VERSION=%%a"
)

echo [OK] Da tim thay Python: !PYTHON_VERSION!

:end_script
echo ===================================================
pause
endlocal
