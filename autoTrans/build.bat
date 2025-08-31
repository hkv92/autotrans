@echo off
setlocal enabledelayedexpansion
title autoTrans Enterprise - Build - Run
chcp 65001 >nul

echo ===================================================
echo =         AUTOTRANS ENTERPRISE BUILD            =
echo ===================================================

:: Tắt các tiến trình nếu đang chạy
echo [KILL] Dang tat tien trinh neu dang chay...
taskkill /f /im autoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
:: Kill process theo tên window title (backup method)
taskkill /f /fi "WINDOWTITLE eq autoTrans Enterprise MVVM*" >nul 2>&1
:: Chờ lâu hơn để đảm bảo ứng dụng đã đóng hoàn toàn
ping -n 2 127.0.0.1 >nul

:: Xóa log files cũ
echo [LOG] Xoa log files cu...
if exist "logs\build.log" del "logs\build.log" >nul 2>&1
if exist "logs\test.log" del "logs\test.log" >nul 2>&1

:: Xóa các file tạm WPF còn sót lại từ build trước
echo [CLEAN] Xoa file tam WPF cu...
for %%f in (autoTrans_*_wpftmp.csproj) do (
    if exist "%%f" (
        echo [CLEAN] Xoa file tam: %%f
        del "%%f" >nul 2>&1
    )
)

:: Clean build cũ
echo [CLEAN] Xoa build cu...
dotnet clean --verbosity quiet

:: Clear NuGet cache để tránh lỗi package corruption
echo [CACHE] Xoa NuGet cache cu...
dotnet nuget locals all --clear >nul 2>&1

:: Restore NuGet packages (fix lỗi CommunityToolkit.Mvvm not found)
echo [RESTORE] Dang restore NuGet packages...
dotnet restore --verbosity minimal
if errorlevel 1 (
    echo [ERROR] NuGet restore that bai!
    echo [SUGGEST] Cac giai phap:
    echo 1. Kiem tra ket noi mang
    echo 2. Kiem tra NuGet sources: dotnet nuget list source
    echo 3. Thu lai: dotnet restore --force
    exit /b 1
)

:: Kiểm tra packages quan trọng đã được restore chưa
echo [VERIFY] Kiem tra packages quan trong...
if not exist "%USERPROFILE%\.nuget\packages\communitytoolkit.mvvm" (
    echo [WARNING] CommunityToolkit.Mvvm chua duoc restore!
    echo [RETRY] Thu restore lai voi --force...
    dotnet restore --force --verbosity minimal
    if errorlevel 1 (
        echo [ERROR] Restore --force that bai!
        exit /b 1
    )
)

echo.
echo [BUILD] Dang build autoTrans Enterprise...
echo [BUILD] Bao gom: Clean Architecture patterns
echo [BUILD] Bao gom: Dependency Injection container
echo [BUILD] Bao gom: Structured logging (Serilog)
echo.

:: Build project và tạo log file
echo [BUILD] Bắt đầu build và ghi log vào logs/build.log...
if not exist logs mkdir logs
chcp 1258 >nul
powershell "dotnet build --configuration Debug --verbosity minimal 2>&1 | Tee-Object -FilePath logs/build.log"
chcp 65001 >nul
if errorlevel 1 (
    echo.
    echo ===================================================
    echo =              BUILD THẤT BẠI                    =
    echo ===================================================
    echo [LOI] Build that bai. Kiem tra loi o tren.
    echo.
    echo [SUGGEST] Cac giai phap:
    echo 1. Kiem tra loi compile o tren
    echo 2. Kiem tra .NET 8 SDK da cai dung
    echo 3. Restart Command Prompt va thu lai
    echo.
    exit /b 1
)

:: Kiểm tra file executable có tồn tại không
set "EXE_PATH=bin\Debug\net8.0-windows\autoTrans.exe"
if not exist "%EXE_PATH%" (
    echo.
    echo ===================================================
    echo =          BUILD HOÀN TẤT NHƯNG CÓ LỖI           =
    echo ===================================================
    echo [ERROR] Khong tim thay file autoTrans.exe!
    echo [CHECK] Duong dan: %CD%\%EXE_PATH%
    echo [SUGGEST] Build co the chua hoan tat hoac bi loi
    echo.
    exit /b 1
)

echo.
echo ===================================================
echo =       BUILD THÀNH CÔNG!                        =
echo ===================================================
echo [SUCCESS] Ung dung da duoc build tai:
echo [PATH] %CD%\%EXE_PATH%

echo.
echo ===================================================
echo =       AUTOTRANS ENTERPRISE READY!             =
echo ===================================================
echo.
echo [TEST] Huong dan test Enterprise App:
echo 1. App se mo voi enterprise UI
echo 2. Test Translation tab
echo 3. Test Settings configuration
echo 4. Check structured logging
echo 5. Verify dependency injection working
echo.
echo [SUCCESS] Dang khoi chay autoTrans Enterprise...
echo [INFO] Console se hien structured logging messages
echo.

:: Chạy app và tắt console
echo [RUN] Starting autoTrans Enterprise...
echo [INFO] App se chay trong background, console se dong tu dong
echo [INFO] Neu muon xem log, check file logs/test.log
echo.

:: Chạy app bằng file .exe và tắt console
start "" "%EXE_PATH%"
echo [DONE] Console dong. App van chay trong background.
pause
exit

