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


title Auto-Build
chcp 65001 >nul
color f0
setlocal enabledelayedexpansion

REM Kiem tra CMakeLists.txt co ton tai khong
if not exist "CMakeLists.txt" (
    echo [ERROR] File CMakeLists.txt KHONG TON TAI!
    pause
    exit
)

REM Lay thoi gian CMakeLists.txt
for /f "usebackq delims=" %%i in (`powershell -NoProfile -Command "(Get-Item 'CMakeLists.txt').LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')"`) do set "CMAKE_TIME=%%i"
echo [INFO] CMakeLists.txt TIME: !CMAKE_TIME!

REM Kiem tra file build_timestamp.txt co ton tai khong
if not exist "build_timestamp.txt" (
    echo build_timestamp.txt KHONG TON TAI!
	pause
	call "2_full_build.bat"
	exit
)

REM Lay thoi gian LAST BUILD TIME
for /f "usebackq delims=" %%i in (`powershell -NoProfile -Command "(Get-Item 'build_timestamp.txt').LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')"`) do set "LAST_BUILD_TIME=%%i"
echo [INFO] LAST BUILD TIME: !LAST_BUILD_TIME!
echo.

REM Su dung PowerShell de so sanh thoi gian CMakeLists.txt
powershell -Command "& {$lastBuild = Get-Date '!LAST_BUILD_TIME!'; $cmake = Get-Item 'CMakeLists.txt'; if ($cmake.LastWriteTime -gt $lastBuild) {exit 1} else {exit 0}}"
if %ERRORLEVEL% equ 1 (
  echo CMakeLists.txt THAY DOI
  pause
  call "2_full_build.bat"
  exit /b
) else (
    echo CMakeLists.txt KHONG THAY DOI
    pause
    exit /b
)

pause