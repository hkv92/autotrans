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
title Kiem tra moi truong QT & Visual Studio
chcp 65001 >nul
color f0

echo ===================================================
echo =       KIEM TRA VISUAL STUDIO BUILD TOOLS      =
echo ===================================================

:: Kiem tra Visual Studio Build Tools
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" (
    set "VSWHERE=%ProgramFiles%\Microsoft Visual Studio\Installer\vswhere.exe"
)

if not exist "%VSWHERE%" (
    echo [LOI] Khong tim thay Visual Studio Build Tools
    echo [INFO] Dang mo trang tai Visual Studio Build Tools...
    start "" "https://visualstudio.microsoft.com/visual-cpp-build-tools/"
    echo.
    echo Luu y: Khi cai dat, hay chon workload "Desktop development with C++".
    goto :end_script
)

:: Lay thong tin Visual Studio
for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -products * -property displayName`) do (
    set "VS_NAME=%%i"
)

for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -products * -property installationVersion`) do (
    set "VS_VERSION=%%i"
)

:: Hien thi thong tin
echo.
echo [OK] Da tim thay Visual Studio:
echo      Ten: %VS_NAME%
echo      Phien ban: %VS_VERSION%

:: Kiem tra Desktop development with C++
"%VSWHERE%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 >nul 2>&1
if not errorlevel 1 (
    echo [OK] "Desktop development with C++" da duoc cai dat.
) else (
    echo [LOI] "Desktop development with C++" chua duoc cai dat.
    echo [INFO] Dang mo Visual Studio Installer...
    start "" "%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vs_installer.exe"
    goto :end_script
)

echo.
echo ===================================================
echo =        KIEM TRA VA SETUP QT FRAMEWORK         =
echo ===================================================
echo.

:: Phần 1: Kiểm tra Qt Framework (LOGIC MOI: Luon chon phien ban moi nhat)
echo DANG KIEM TRA QT FRAMEWORK...
set "QT_FOUND=0"
set "QT_BASE_PATH="
set "QT_VERSIONS_FOUND=0"

echo [INFO] Tim tat ca Qt versions trong thu muc mac dinh...
echo.
echo [SCAN] Dang quet tat ca Qt versions...
:: Su dung phuong phap quet thu muc an toan hon de tranh loi he thong
for /f "usebackq delims=" %%d in (`dir /b /ad "C:\Qt\6.*" 2^>nul`) do (
    set /a "QT_VERSIONS_FOUND+=1"
    
    set "CURRENT_FOUND_PATH=C:\Qt\%%d"
    echo   [FOUND] Qt version: !CURRENT_FOUND_PATH!
    
    :: Luon ghi de de lay phien ban moi nhat.
    set "QT_BASE_PATH=!CURRENT_FOUND_PATH!"
)

if %QT_VERSIONS_FOUND% gtr 0 (
    set "QT_FOUND=1"
    echo.
    echo [SELECTED] Da chon phien ban Qt moi nhat de cau hinh: %QT_BASE_PATH%
)

if "%QT_FOUND%"=="1" (
    echo [OK] Da tim thay Qt Framework
    goto :qt_setup_paths
) else (
    echo [LOI] Khong tim thay bat ky phien ban Qt nao.
    echo [INFO] Dang mo trang tai Qt...
    start "" "https://www.qt.io/download-qt-installer"
    echo.
    echo Luu y: Khi cai dat Qt, hay chon it nhat cac module sau:
    echo      - MSVC 2022 64-bit
    echo      - Qt Network Authorization
    echo      - CMake, Qt Creator
    goto :end_script
)


:qt_setup_paths
echo.
echo ---------------------------------------------------
echo.

:: Phần 2: Kiểm tra và Setup PATH Components
echo DANG KIEM TRA CAC THANH PHAN QT...

:: Khởi tạo variables
set "MSVC_PATH="
set "MINGW_PATH="
set "CMAKE_PATH="
set "QTCREATOR_PATH="
set "NETWORKAUTH_PATH="
set "NETWORKAUTH_FOUND=0"

echo [1] Tim Qt MSVC Compiler...
for /d %%c in ("%QT_BASE_PATH%\msvc*64*") do (
    if exist "%%c\bin\qmake.exe" set "MSVC_PATH=%%c\bin"
)
if defined MSVC_PATH (echo      [OK] Tim thay: %MSVC_PATH%) else (echo      [WARNING] Khong tim thay)

echo [2] Tim Qt MinGW Compiler...
for /d %%t in (C:\Qt\Tools\mingw*64*) do (
    if exist "%%t\bin\gcc.exe" set "MINGW_PATH=%%t\bin"
)
if defined MINGW_PATH (echo      [OK] Tim thay: %MINGW_PATH%) else (echo      [WARNING] Khong tim thay)

echo [3] Tim Qt CMake...
for /d %%t in (C:\Qt\Tools\CMake*) do (
    if exist "%%t\bin\cmake.exe" set "CMAKE_PATH=%%t\bin"
)
if defined CMAKE_PATH (echo      [OK] Tim thay: %CMAKE_PATH%) else (echo      [WARNING] Khong tim thay)

echo [4] Tim Qt Creator...
for /d %%t in (C:\Qt\Tools\QtCreator*) do (
    if exist "%%t\bin\qtcreator.exe" set "QTCREATOR_PATH=%%t\bin"
)
if defined QTCREATOR_PATH (echo      [OK] Tim thay: %QTCREATOR_PATH%) else (echo      [WARNING] Khong tim thay)

echo [5] Tim Qt NetworkAuth Module...
for /d %%v in ("%QT_BASE_PATH%\msvc*64") do (
    if exist "%%v\lib\cmake\Qt6NetworkAuth\" (
        set "NETWORKAUTH_FOUND=1"
        set "NETWORKAUTH_PATH=%%v\lib\cmake\Qt6NetworkAuth"
    )
)
if "%NETWORKAUTH_FOUND%"=="1" (echo      [OK] Tim thay: %NETWORKAUTH_PATH%) else (echo      [WARNING] Khong tim thay)

echo.
echo ---------------------------------------------------

:: Tự động thêm các thành phần vào PATH
echo.
echo ===================================================
echo =            SETUP PATH ENVIRONMENT             =
echo ===================================================
echo.
echo [INFO] Tu dong them cac thanh phan vao PATH HE THONG...
    echo.
    echo [INFO] Dang kiem tra va them cac thanh phan vao PATH...

    set "SYSTEM_PATH_CURRENT="
    for /f "tokens=2*" %%a in ('reg query "HKLM\System\CurrentControlSet\Control\Session Manager\Environment" /v Path 2^>nul') do (
        set "SYSTEM_PATH_CURRENT=%%b"
    )
    
    set "USER_PATH_CURRENT="
    for /f "tokens=2*" %%a in ('reg query "HKCU\Environment" /v Path 2^>nul') do (
        set "USER_PATH_CURRENT=%%b"
    )
    
    set "COMBINED_PATHS_FOR_CHECKING=%SYSTEM_PATH_CURRENT%;%USER_PATH_CURRENT%"
    set "NEW_SYSTEM_PATH=%SYSTEM_PATH_CURRENT%"
    set "ADDED_COUNT=0"

    if not "%MSVC_PATH%"=="" (
        echo !COMBINED_PATHS_FOR_CHECKING! | findstr /i /c:"%MSVC_PATH%" >nul
        if errorlevel 1 (
            set "NEW_SYSTEM_PATH=!NEW_SYSTEM_PATH!;%MSVC_PATH%"
            echo [ADD] Them MSVC PATH: %MSVC_PATH%
            set /a "ADDED_COUNT+=1"
        ) else (
            echo [SKIP] MSVC PATH da co trong PATH.
        )
    )

    if not "%MINGW_PATH%"=="" (
        echo !COMBINED_PATHS_FOR_CHECKING! | findstr /i /c:"%MINGW_PATH%" >nul
        if errorlevel 1 (
            set "NEW_SYSTEM_PATH=!NEW_SYSTEM_PATH!;%MINGW_PATH%"
            echo [ADD] Them MinGW PATH: %MINGW_PATH%
            set /a "ADDED_COUNT+=1"
        ) else (
            echo [SKIP] MinGW PATH da co trong PATH.
        )
    )

    if not "%CMAKE_PATH%"=="" (
        echo !COMBINED_PATHS_FOR_CHECKING! | findstr /i /c:"%CMAKE_PATH%" >nul
        if errorlevel 1 (
            set "NEW_SYSTEM_PATH=!NEW_SYSTEM_PATH!;%CMAKE_PATH%"
            echo [ADD] Them CMake PATH: %CMAKE_PATH%
            set /a "ADDED_COUNT+=1"
        ) else (
            echo [SKIP] CMake PATH da co trong PATH.
        )
    )

    if not "%QTCREATOR_PATH%"=="" (
        echo !COMBINED_PATHS_FOR_CHECKING! | findstr /i /c:"%QTCREATOR_PATH%" >nul
        if errorlevel 1 (
            set "NEW_SYSTEM_PATH=!NEW_SYSTEM_PATH!;%QTCREATOR_PATH%"
            echo [ADD] Them Qt Creator PATH: %QTCREATOR_PATH%
            set /a "ADDED_COUNT+=1"
        ) else (
            echo [SKIP] Qt Creator PATH da co trong PATH.
        )
    )

    echo.
    if !ADDED_COUNT! gtr 0 (
        echo [INFO] Dang cap nhat PATH HE THONG voi !ADDED_COUNT! thanh phan moi...
        setx PATH "!NEW_SYSTEM_PATH!" /m >nul
        if errorlevel 1 (
            echo [ERROR] Khong the cap nhat PATH. Co the do vuot qua gioi han ky tu.
        ) else (
            echo [OK] Da cap nhat PATH HE THONG thanh cong!
            echo [INFO] Vui long mo lai CMD hoac khoi dong lai may de PATH co hieu luc.
        )
    ) else (
        echo [INFO] Tat ca cac thanh phan da co trong PATH. Khong can cap nhat.
    )

:: Hiển thị kết quả cuối cùng
echo.
echo ===================================================
echo =                  KET QUA                        =
echo ===================================================
echo.
echo [KET QUA] Qt Framework da duoc cau hinh!
echo.
echo Qt Version dang su dung: %QT_BASE_PATH%
echo.
echo Cac cong cu da duoc tim thay:
if defined MSVC_PATH (echo [OK] Qt MSVC Compiler) else (echo [MISSING] Qt MSVC Compiler)
if defined MINGW_PATH (echo [OK] Qt MinGW Compiler) else (echo [MISSING] Qt MinGW Compiler)
if defined CMAKE_PATH (echo [OK] CMake Build System) else (echo [MISSING] CMake Build System)
if defined QTCREATOR_PATH (echo [OK] Qt Creator IDE) else (echo [MISSING] Qt Creator IDE)

if "%NETWORKAUTH_FOUND%"=="1" (
    echo [OK] Qt Network Authorization Module
    echo.
    echo [SUCCESS] Tat ca yeu cau da du! Ban co the bat dau phat trien App!
) else (
    echo [MISSING] Qt Network Authorization Module
    echo.
    echo [WARNING] Thieu NetworkAuth module!
    echo [ACTION] Vui long cai NetworkAuth bang Qt Maintenance Tool:
    echo           1. Mo Qt Maintenance Tool
    echo           2. Chon "Add or remove components"
    echo           3. Tim den phien ban %QT_BASE_PATH% va mo rong no
    echo           4. Tich chon "Qt Network Authorization"
    echo           5. Click "Next" va "Update" de cai dat
)

goto :end_script

:: Da xoa bo cac ham con khong con su dung
:end_script
echo.
echo ===================================================
echo Script finished. Press any key to exit.
pause
endlocal
