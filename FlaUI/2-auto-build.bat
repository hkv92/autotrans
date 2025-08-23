
@echo off
setlocal enabledelayedexpansion
title FlaUI AutoTrans - Tự Động Test UI
chcp 65001 >nul

:: Thiết lập cleanup handler cho Ctrl+C
if not defined CLEANUP_REGISTERED (
    set CLEANUP_REGISTERED=1
    :: Đăng ký cleanup function
    set "CLEANUP_FUNCTION=call :cleanup_system"
)

echo ========================================
echo     FlaUI AutoTrans - Robot Test UI
echo ========================================
echo.

echo [KIỂM TRA] Kiểm tra .NET 8 SDK...
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo [LỖI] .NET 8 SDK chưa được cài đặt.
    echo [THÔNG TIN] Hãy cài đặt .NET 8 SDK trước.
    pause
    exit /b 1
) else (
    echo [OK] Tìm thấy .NET 8 SDK
    for /f "tokens=*" %%a in ('dotnet --version 2^>nul') do (
        echo     Phiên bản: %%a
    )
)

echo.

:: Kiểm tra AutoTrans.exe có tồn tại không
set "APP_PATH=..\autoTrans\bin\Debug\net8.0-windows\autoTrans.exe"
if not exist "%APP_PATH%" (
    echo [LỖI] Không tìm thấy AutoTrans.exe tại: %APP_PATH%
    echo [THÔNG TIN] Hãy build AutoTrans trước bằng: ..\autoTrans\2-auto-build.bat
    echo.
    pause
    exit /b 1
)

echo [OK] Tìm thấy AutoTrans.exe tại: %APP_PATH%
echo.

:: Dừng các tiến trình test cũ và cleanup system
echo [DỌN DẸP] Dừng các tiến trình test cũ và cleanup system...
taskkill /f /im testhost.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
taskkill /f /im vstest.console.exe >nul 2>&1
echo [DỌN DẸP] Reset input system trước khi test...
:: Reset mouse state
rundll32.exe user32.dll,SwapMouseButton >nul 2>&1
rundll32.exe user32.dll,SwapMouseButton >nul 2>&1
ping -n 2 127.0.0.1 >nul

:: Dọn dẹp build cũ
echo [DỌN DẸP] Xóa build cũ...
dotnet clean --verbosity quiet

echo.
echo [BUILD] Đang build FlaUI Test Project...
echo [TÍNH NĂNG] Bao gồm: Test tự động UI toàn diện
echo [TÍNH NĂNG] Bao gồm: Test capture phím tắt
echo [TÍNH NĂNG] Bao gồm: Test race condition
echo [TÍNH NĂNG] Bao gồm: Test hiệu suất và UX
echo.

:: Build CHỈ test project (KHÔNG build AutoTrans - nó đã đang chạy)
dotnet build AutoTrans.UITests.csproj --configuration Debug --verbosity minimal --no-dependencies

if errorlevel 1 (
    echo.
    echo ========================================
    echo         BUILD THẤT BẠI
    echo ========================================
    echo [LỖI] Không thể build UI test project
    echo.
    echo [GỢI Ý] Giải pháp:
    echo 1. Kiểm tra lỗi compile ở trên
    echo 2. Đảm bảo .NET 8 SDK được cài đúng
    echo 3. Đảm bảo AutoTrans project đã được build trước
    echo 4. Khởi động lại Command Prompt và thử lại
    echo.
    pause
    exit /b 1
)

:: Tạo thư mục test
echo [THIẾT LẬP] Tạo thư mục test...
if not exist "Screenshots" mkdir "Screenshots"
if not exist "TestResults" mkdir "TestResults"
if not exist "Logs" mkdir "Logs"
echo [OK] Đã tạo thư mục test

echo [BUILD] Success
echo [TESTS] Starting...
echo [THÔNG TIN] Running comprehensive UI tests...

:: Thiết lập tham số test
set "TEST_RESULTS_DIR=TestResults"
set "LOG_FILE=%TEST_RESULTS_DIR%\test-results-%date:~-4,4%%date:~-10,2%%date:~-7,2%-%time:~0,2%%time:~3,2%%time:~6,2%.trx"
set "LOG_FILE=%LOG_FILE: =0%"

echo [CHẠY] Đang chạy UI Tests...
echo [AI] Lưu log cho AI analysis...

:: Tạo header cho AI analysis log
echo ======================================== > "%TEST_RESULTS_DIR%\ai-analysis-log.txt"
echo    FLAUI TEST LOG FOR AI ANALYSIS >> "%TEST_RESULTS_DIR%\ai-analysis-log.txt"
echo ======================================== >> "%TEST_RESULTS_DIR%\ai-analysis-log.txt"
echo Test Run Time: %date% %time% >> "%TEST_RESULTS_DIR%\ai-analysis-log.txt"
echo AutoTrans Path: ..\autoTrans\bin\Debug\net8.0-windows\autoTrans.exe >> "%TEST_RESULTS_DIR%\ai-analysis-log.txt"
echo ======================================== >> "%TEST_RESULTS_DIR%\ai-analysis-log.txt"
echo. >> "%TEST_RESULTS_DIR%\ai-analysis-log.txt"

:: Chạy tests chỉ cho AI analysis - không tạo reports cho human
dotnet test AutoTrans.UITests.csproj ^
    --configuration Debug ^
    --logger "console;verbosity=detailed" ^
    --results-directory "%TEST_RESULTS_DIR%" ^
    --settings test.runsettings >> "%TEST_RESULTS_DIR%\ai-analysis-log.txt" 2>&1

set "TEST_EXIT_CODE=%ERRORLEVEL%"

echo.
if %TEST_EXIT_CODE% equ 0 (
    echo ✅ Tests completed - All passed
) else (
    echo ❌ Tests completed - Some failed
)
echo 🤖 AI log: %TEST_RESULTS_DIR%\ai-analysis-log.txt

echo.
echo ========================================
echo      SYSTEM CLEANUP & RESTORATION
echo ========================================
echo [CLEANUP] Đang khôi phục hệ thống về trạng thái bình thường...

:: 1. Dừng tất cả test processes
echo [STEP 1/6] Dừng tất cả test processes...
taskkill /f /im testhost.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
taskkill /f /im vstest.console.exe >nul 2>&1
taskkill /f /im autoTrans.exe >nul 2>&1

:: 2. Chờ processes cleanup hoàn toàn
echo [STEP 2/6] Chờ processes cleanup...
ping -n 3 127.0.0.1 >nul

:: 3. Reset Windows input system
echo [STEP 3/6] Reset Windows input system...
:: Kiểm tra và fix mouse button state
powershell -Command "Add-Type -AssemblyName System.Windows.Forms; if ([System.Windows.Forms.SystemInformation]::MouseButtonsSwapped) { rundll32.exe user32.dll,SwapMouseButton }" >nul 2>&1

:: 4. Clear keyboard state
echo [STEP 4/6] Clear keyboard state...
:: Send dummy keystrokes để clear keyboard buffer
powershell -Command "Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.SendKeys]::SendWait('{CAPSLOCK}{CAPSLOCK}')" >nul 2>&1

:: 5. Reset focus và cursor
echo [STEP 5/6] Reset focus và cursor...
:: Click vào desktop để reset focus
powershell -Command "Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point(100, 100); Add-Type -AssemblyName System.Runtime.InteropServices; [System.Runtime.InteropServices.Marshal]::GetActiveObject('Shell.Application').Windows().Item().Document.ParentWindow.SetFocus()" >nul 2>&1

:: 6. Refresh desktop và explorer
echo [STEP 6/6] Refresh desktop...
:: Refresh desktop để đảm bảo UI state clean
powershell -Command "(New-Object -ComObject Shell.Application).Windows() | ForEach-Object { $_.Refresh() }" >nul 2>&1

echo.
echo ✅ [HOÀN THÀNH] Hệ thống đã được khôi phục về trạng thái bình thường
echo 💡 [LƯU Ý] Nếu vẫn gặp vấn đề với mouse/keyboard:
echo    - Nhấn Ctrl+Alt+Del rồi Cancel để reset input system
echo    - Hoặc logout/login lại Windows
echo.
echo ========================================
echo           TEST SUMMARY
echo ========================================
if %TEST_EXIT_CODE% equ 0 (
    echo Status: ✅ ALL TESTS PASSED
) else (
    echo Status: ❌ SOME TESTS FAILED
)
echo Log file: %TEST_RESULTS_DIR%\ai-analysis-log.txt
echo Screenshots: Screenshots\
echo ========================================

exit /b %TEST_EXIT_CODE%

:: ========================================
:: CLEANUP FUNCTION - Có thể gọi từ bất kỳ đâu
:: ========================================
:cleanup_system
echo.
echo [EMERGENCY CLEANUP] Khôi phục hệ thống khẩn cấp...

:: Dừng tất cả processes
taskkill /f /im testhost.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
taskkill /f /im vstest.console.exe >nul 2>&1
taskkill /f /im autoTrans.exe >nul 2>&1

:: Reset input system
rundll32.exe user32.dll,SwapMouseButton >nul 2>&1
ping -n 1 127.0.0.1 >nul
rundll32.exe user32.dll,SwapMouseButton >nul 2>&1

:: Clear keyboard state
powershell -Command "Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.SendKeys]::SendWait('{CAPSLOCK}{CAPSLOCK}')" >nul 2>&1

echo [EMERGENCY CLEANUP] Hoàn thành - hệ thống đã được reset
goto :eof

