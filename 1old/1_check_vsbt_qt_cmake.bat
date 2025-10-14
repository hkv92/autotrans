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
title 
chcp 65001 >nul
color f0

echo ===================================================
echo =        KIEM TRA VISUAL STUDIO BUILD TOOLS      =
echo ===================================================

:: Kiem tra Visual Studio Build Tools
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" (
    set "VSWHERE=%ProgramFiles%\Microsoft Visual Studio\Installer\vswhere.exe"
)

if not exist "%VSWHERE%" (
    echo [LOI] Khong tim thay Visual Studio Build Tools
    echo [INFO] Dang mo trang tai Visual Studio Build Tools...
    start "" "C:\Program Files\CocCoc\Browser\Application\browser.exe" "https://visualstudio.microsoft.com/visual-cpp-build-tools/"
    echo.
	echo Luu y: Khi cai dat Qt, hay chon it nhat cac module sau:
    echo       - MSVC vXXX - VS 2022 C x64/x86 build tools"(Mặc định)"
    echo       - Windows 10/11 SDK" "[Da bao gom]"
    echo       - CMake" "[Da bao gom]"
    echo       - Qt Creator "[Da bao gom]"
	echo       - C ATL for latest v143 build tools "[THÊM]"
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
echo     Ten: %VS_NAME%
echo     Phien ban: %VS_VERSION%

:: Kiem tra Desktop development with C++
for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64`) do (
    set "HAS_CPP=1"
)

if defined HAS_CPP (
    echo [OK] "Desktop development with C++ da duoc cai dat"
) else (
    echo [LOI] "Desktop development with C++ chua duoc cai dat"
    echo [INFO] Dang mo Visual Studio Installer...
    start "" "%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vs_installer.exe"
)
echo.
echo ===================================================
echo =          KIEM TRA VA SETUP QT FRAMEWORK        =
echo ===================================================
echo.

:: Phần 1: Kiểm tra Qt Framework
echo DANG KIEM TRA QT FRAMEWORK...
set "QT_FOUND=0"
set "QT_BASE_PATH="

:: Tìm Qt trong PATH trước
where qmake >nul 2>&1
if not errorlevel 1 (
    echo [OK] Tim thay qmake trong PATH
    for /f "tokens=*" %%a in ('where qmake') do (
        set "QT_FOUND=1"
        echo     Duong dan: %%a
        goto :check_qt_version
    )
)

:: Nếu không có trong PATH, tìm trong thư mục Qt
if "%QT_FOUND%"=="0" (
    echo [INFO] Tim Qt trong thu muc mac dinh...
    for /d %%d in (C:\Qt\6.*) do (
        if exist "%%d" (
            echo     Tim thay Qt version: %%d
            set "QT_BASE_PATH=%%d"
            set "QT_FOUND=1"
            goto :check_qt_version
        )
    )
    
    for /d %%d in (C:\Qt\5.*) do (
        if exist "%%d" (
            echo     Tim thay Qt version: %%d
            set "QT_BASE_PATH=%%d"
            set "QT_FOUND=1"
            goto :check_qt_version
        )
    )
)

:check_qt_version
if "%QT_FOUND%"=="1" (
    if not "%QT_BASE_PATH%"=="" (
        :: Lấy thông tin phiên bản từ qmake nếu có
        for /d %%c in ("%QT_BASE_PATH%\*64*") do (
            if exist "%%c\bin\qmake.exe" (
                echo [OK] Da tim thay Qt Framework tai: %%c
                for /f "tokens=*" %%a in ('"%%c\bin\qmake.exe" --version 2^>nul') do (
                    echo     %%a
                    goto :qt_setup_paths
                )
            )
        )
        :: Nếu không tìm thấy qmake trong thư mục Qt
        echo [WARNING] Tim thay thu muc Qt nhung khong co qmake.exe
        echo     Thu muc: %QT_BASE_PATH%
        echo [LOI] Qt Framework chua duoc cai dat day du
        echo [INFO] Dang mo trang tai Qt...
        start "" "C:\Program Files\CocCoc\Browser\Application\browser.exe" "https://www.qt.io/download-qt-installer"
        echo.
        echo Luu y: Khi cai dat Qt, hay chon it nhat cac module sau:
        echo       - MSVC 2022 64-bit "[THÊM]"
        echo       - MinGW 11.2.0 64-bit "[Da bao gom]"
        echo       - CMake "[Da bao gom]"
        echo       - Qt Creator "[Da bao gom]"
        echo.
        echo Chay lai script sau khi cai dat xong!
        goto :end_script
    ) else (
        echo [OK] Da tim thay Qt Framework
        for /f "tokens=*" %%a in ('qmake --version 2^>nul') do (
            echo     %%a
            goto :qt_setup_paths
        )
    )
) else (
    echo [LOI] Qt Framework chua duoc cai dat
    echo [INFO] Dang mo trang tai Qt...
    start "" "C:\Program Files\CocCoc\Browser\Application\browser.exe" "https://www.qt.io/download-qt-installer"
    echo.
    echo Luu y: Khi cai dat Qt, hay chon it nhat cac module sau:
    echo       - Qt Core
    echo       - Qt Widgets
    echo       - Qt Network
    echo       - MSVC 2022 64-bit (BAT BUOC)
    echo       - MinGW 11.2.0 64-bit
    echo       - CMake (da bao gom)
    echo       - Qt Creator
    echo.
    echo Chay lai script sau khi cai dat xong!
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

:: Tìm Qt base path nếu chưa có
if "%QT_BASE_PATH%"=="" (
    for /d %%d in (C:\Qt\6.* C:\Qt\5.*) do (
        if exist "%%d" (
            set "QT_BASE_PATH=%%d"
            goto :find_components
        )
    )
)

:find_components
echo [1] Tim Qt MSVC Compiler...
for /d %%c in ("%QT_BASE_PATH%\msvc*64*") do (
    if exist "%%c\bin\qmake.exe" (
        set "MSVC_PATH=%%c\bin"
        echo     [OK] Tim thay: %%c\bin
        goto :find_mingw
    )
)
echo     [WARNING] Khong tim thay MSVC compiler

:find_mingw
echo [2] Tim Qt MinGW Compiler...
for /d %%t in (C:\Qt\Tools\mingw*64*) do (
    if exist "%%t\bin\gcc.exe" (
        set "MINGW_PATH=%%t\bin"
        echo     [OK] Tim thay: %%t\bin
        goto :find_cmake
    )
)
echo     [WARNING] Khong tim thay MinGW compiler

:find_cmake
echo [3] Tim Qt CMake...
for /d %%t in (C:\Qt\Tools\CMake*) do (
    if exist "%%t\bin\cmake.exe" (
        set "CMAKE_PATH=%%t\bin"
        echo     [OK] Tim thay: %%t\bin
        goto :find_qtcreator
    )
)
echo     [WARNING] Khong tim thay CMake

:find_qtcreator
echo [4] Tim Qt Creator...
for /d %%t in (C:\Qt\Tools\QtCreator*) do (
    if exist "%%t\bin\qtcreator.exe" (
        set "QTCREATOR_PATH=%%t\bin"
        echo     [OK] Tim thay: %%t\bin
        goto :check_current_path
    )
)
echo     [WARNING] Khong tim thay Qt Creator

:check_current_path
echo.
echo ---------------------------------------------------
echo.
echo DANG KIEM TRA PATH

:: Kiểm tra từng component có trong PATH chưa
if not "%MSVC_PATH%"=="" (
    echo "%PATH%" | findstr /i /c:"%MSVC_PATH%" >nul
    if errorlevel 1 (
        echo [INFO] MSVC PATH chua co trong PATH
    ) else (
        echo [OK] MSVC PATH da co trong PATH
    )
)

if not "%MINGW_PATH%"=="" (
    echo "%PATH%" | findstr /i /c:"%MINGW_PATH%" >nul
    if errorlevel 1 (
        echo [INFO] MinGW PATH chua co trong PATH
    ) else (
        echo [OK] MinGW PATH da co trong PATH
    )
)

if not "%CMAKE_PATH%"=="" (
    echo "%PATH%" | findstr /i /c:"%CMAKE_PATH%" >nul
    if errorlevel 1 (
        echo [INFO] CMake PATH chua co trong PATH
    ) else (
        echo [OK] CMake PATH da co trong PATH
    )
)

if not "%QTCREATOR_PATH%"=="" (
    echo "%PATH%" | findstr /i /c:"%QTCREATOR_PATH%" >nul
    if errorlevel 1 (
        echo [INFO] Qt Creator PATH chua co trong PATH
    ) else (
        echo [OK] Qt Creator PATH da co trong PATH
    )
)

:: Hiển thị kết quả cuối cùng
if "%QT_FOUND%"=="1" (
    echo [KET QUA] Qt Framework da duoc cai dat!
    echo.
    echo Cac cong cu da duoc cai dat:
    if not "%MSVC_PATH%"=="" echo [OK] Qt MSVC Compiler
    if not "%MINGW_PATH%"=="" echo [OK] Qt MinGW Compiler  
    if not "%CMAKE_PATH%"=="" echo [OK] CMake Build System
    if not "%QTCREATOR_PATH%"=="" echo [OK] Qt Creator IDE
    echo.
    echo Ban co the bat dau phat trien App!
) else (
    echo [KET QUA] Can cai dat Qt Framework truoc
)

:end_script
echo ===================================================
pause
endlocal