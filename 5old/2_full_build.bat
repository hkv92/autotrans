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
title Full-Build
chcp 65001 >nul
color f0

echo ===================================================
echo =  TAO PROJECT VA BIEN DICH UNG DUNG (RAW INPUT) =
echo ===================================================

:: Kiểm tra Raw Input requirements
echo [CHECK] Kiem tra Windows version cho Raw Input API...
for /f "tokens=4-5 delims=. " %%i in ('ver') do set VERSION=%%i.%%j
echo [INFO] Windows version: %VERSION%
if "%VERSION%" geq "6.0" (
    echo [OK] Windows ho tro Raw Input API (Windows Vista/7+^)
) else (
    echo [WARNING] Windows cu, Raw Input co the khong hoat dong tot
)

echo.

:: Kiểm tra CMake đã được cài đặt
echo [CHECK] Kiem tra CMake...
where cmake >nul 2>nul
if errorlevel 1 (
    echo [LOI] CMake chua duoc cai dat hoac chua co trong PATH.
    echo [INFO] Hay chay 1_check_vsbt_qt_cmake.bat truoc.
    echo [TIP] Hoac restart Command Prompt va thu lai.
    pause
    exit /b 1
) else (
    echo [OK] Tim thay CMake
    for /f "tokens=*" %%a in ('cmake --version 2^>nul ^| findstr "cmake version"') do (
        echo     %%a
    )
)

echo.

:: Tắt các tiến trình nếu đang chạy
echo Dang tat tien trinh neu dang chay...
taskkill /f /im cmake.exe >nul 2>&1
taskkill /f /im cl.exe >nul 2>&1
taskkill /f /im msbuild.exe >nul 2>&1
taskkill /f /im ninja.exe >nul 2>&1
taskkill /f /im link.exe >nul 2>&1
taskkill /f /im devenv.exe >nul 2>&1
taskkill /f /im qtcreator.exe >nul 2>&1
taskkill /f /im autoTrans.exe >nul 2>&1
:: Chờ một chút để đảm bảo ứng dụng đã đóng hoàn toàn
ping -n 2 127.0.0.1 >nul

:: Xóa thư mục build cũ nếu tồn tại
if exist "build" (
    echo [DELETE] XOA THUC MUC BUILD
    rmdir /s /q build
)

:: Tạo thư mục build mới
echo [BUILD] TAO THU MUC BUILD
mkdir build

cd build

echo.
echo [CMAKE] Dang tao project voi Visual Studio (MSVC)...
echo [CMAKE] Kieu build: Debug
echo [CMAKE] Enhanced: LearnKeyboardDialog với Qt Events Only
echo [CMAKE] Qt Version: 6.9.1 (with NetworkAuth)
echo.

:: Set Qt 6.9.1 path for NetworkAuth support
set CMAKE_PREFIX_PATH=C:\Qt\6.9.1\msvc2022_64

:: Chạy CMake để tạo project Visual Studio với Debug mode
cmake -G "Visual Studio 17 2022" -A x64 -DCMAKE_BUILD_TYPE=Debug ..

if errorlevel 1 (
    echo.
    echo [LOI] Khong the tao project. Kiem tra loi o tren.
    cd ..
    pause
    exit /b 1
)

echo.
echo ===================================================
echo =     TAO PROJECT THANH CONG! (RAW INPUT v2.0)  =
echo ===================================================
echo.

echo [COMPILE] Dang bien dich ung dung voi cau hinh Debug...
echo [COMPILE] Bao gom Raw Input Handler va Enhanced Learning Dialog
echo [COMPILE] Qua trinh nay co the mat vai phut, xin vui long cho...
echo.

:: Biên dịch ứng dụng bằng CMake
cmake --build . --config Debug

if errorlevel 1 (
    echo.
    echo ===================================================
    echo =          BUILD FULL THẤT BẠI                   =
    echo ===================================================
    echo [LOI] Biên dịch thất bại. Kiểm tra lỗi ở trên.
    echo.
    echo [SUGGEST] Các giải pháp:
    echo 1. Kiểm tra lỗi compile ở trên
    echo 2. Kiểm tra CMake và Visual Studio đã cài đúng
    echo 3. Restart Command Prompt và thử lại
    echo.
    cd ..
    pause
    exit /b 1
)

:: Sao chép DLL vào thư mục Debug
echo [DEPLOY] Dang sao chep TextReplacer.dll vao thu muc Debug...
copy /Y "bin\Debug\TextReplacer.dll" "Debug\"
if %ERRORLEVEL% == 0 (
    echo [DEPLOY] TextReplacer.dll da duoc sao chep thanh cong.
) else (
    echo [WARNING] Khong the sao chep TextReplacer.dll.
)

echo.
echo ===================================================
echo =       BIEN DICH THANH CONG! (RAW INPUT)       =
echo ===================================================

:: Kiểm tra file executable có tồn tại không
set "EXE_PATH=Debug\autoTrans.exe"
if not exist "%EXE_PATH%" (
    echo.
    echo ===================================================
    echo =          BUILD HOÀN TẤT NHƯNG CÓ LỖI           =
    echo ===================================================
    echo [ERROR] Không tìm thấy file autoTrans.exe!
    echo [CHECK] Đường dẫn: %CD%\Debug\autoTrans.exe
    echo [SUGGEST] Build có thể chưa hoàn tất hoặc bị lỗi
    echo.
    cd ..
    pause
    exit /b 1
)

echo.
echo ===================================================
echo =       FULL BUILD THÀNH CÔNG!                   =
echo ===================================================
echo [SUCCESS] Ứng dụng đã được biên dịch tại:
echo [PATH] %CD%\Debug\autoTrans.exe

REM Cập nhật timestamp build thành công (đồng bộ với 3_auto_build.bat)
cd ..
powershell -Command "Get-Date -Format 'yyyy-MM-dd HH:mm:ss' | Out-File -FilePath 'last_build_time.txt' -Encoding ASCII -NoNewline"
echo [TIMESTAMP] Đã cập nhật thời gian full build thành công
echo.

echo [AUTO-RUN] Đang khởi chạy autoTrans...
echo [SUCCESS] Full build thành công - App sẽ mở ngay!
cd build
start "" "%EXE_PATH%"
cd ..

:: Tắt console ngay (không đợi)
exit
endlocal 