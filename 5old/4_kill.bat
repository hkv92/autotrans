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
title Auto-Build
chcp 65001 >nul
color f0

echo [PROCESS] Dang tat cac tien trinh co the gay xung dot...
taskkill /f /im cmake.exe 2>nul
taskkill /f /im cl.exe 2>nul
taskkill /f /im msbuild.exe 2>nul
taskkill /f /im ninja.exe 2>nul
taskkill /f /im link.exe 2>nul
taskkill /f /im devenv.exe 2>nul
taskkill /f /im qtcreator.exe 2>nul
taskkill /f /im AutoTranslate.exe 2>nul
:: Chờ một chút để đảm bảo ứng dụng đã đóng hoàn toàn
ping -n 2 127.0.0.1 >nul
