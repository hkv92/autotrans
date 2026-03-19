@echo off
setlocal enabledelayedexpansion
title AutoTrans Unit Tests - An toàn và Nhanh
chcp 65001 >nul

echo ========================================
echo     AUTOTRANS UNIT TESTS
echo ========================================
echo 🎯 Test logic business mà KHÔNG ảnh hưởng hệ thống
echo ⚡ Nhanh, an toàn, chính xác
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

:: Kiểm tra AutoTrans project có tồn tại không
set "AUTOTRANS_PROJECT=..\autoTrans\autoTrans.csproj"
if not exist "%AUTOTRANS_PROJECT%" (
    echo [LỖI] Không tìm thấy AutoTrans project tại: %AUTOTRANS_PROJECT%
    echo [THÔNG TIN] Đảm bảo Unit-Tests nằm trong thư mục autoTrans
    echo.
    pause
    exit /b 1
)

echo [OK] Tìm thấy AutoTrans project tại: %AUTOTRANS_PROJECT%
echo.

:: Dừng các tiến trình test cũ
echo [DỌN DẸP] Dừng các tiến trình test cũ...
taskkill /f /im testhost.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
taskkill /f /im vstest.console.exe >nul 2>&1
ping -n 2 127.0.0.1 >nul

:: Dọn dẹp build cũ
echo [DỌN DẸP] Xóa build cũ...
dotnet clean --verbosity quiet

echo.
echo [BUILD] Đang build Unit Test Project...
echo [TÍNH NĂNG] Bao gồm: Test Master-Slave pattern fix
echo [TÍNH NĂNG] Bao gồm: Test shortcut capture logic
echo [TÍNH NĂNG] Bao gồm: Test ViewModel behavior
echo [TÍNH NĂNG] Bao gồm: Test state synchronization
echo.

:: Build với dependencies để đảm bảo tương thích
dotnet build AutoTrans.UnitTests.csproj --configuration Debug --verbosity minimal

if errorlevel 1 (
    echo.
    echo ========================================
    echo         BUILD THẤT BẠI
    echo ========================================
    echo [LỖI] Không thể build Unit Test project
    echo.
    echo [GỢI Ý] Giải pháp:
    echo 1. Kiểm tra lỗi compile ở trên
    echo 2. Đảm bảo .NET 8 SDK được cài đúng
    echo 3. Đảm bảo AutoTrans project tương thích
    echo 4. Kiểm tra package version conflicts
    echo 5. Khởi động lại Command Prompt và thử lại
    echo.
    pause
    exit /b 1
)

:: Tạo thư mục test results
echo [THIẾT LẬP] Tạo thư mục test results...
if not exist "TestResults" mkdir "TestResults"
if not exist "TestData" mkdir "TestData"
echo [OK] Đã tạo thư mục test

echo [BUILD] Success
echo [TESTS] Starting Unit Tests...
echo [THÔNG TIN] Running safe, fast, accurate tests...

echo.

:: Thiết lập tham số test
set "TEST_RESULTS_DIR=TestResults"
set "LOG_FILE=%TEST_RESULTS_DIR%\test-results-%date:~-4,4%%date:~-10,2%%date:~-7,2%-%time:~0,2%%time:~3,2%%time:~6,2%.trx"
set "LOG_FILE=%LOG_FILE: =0%"

echo [CHẠY] Đang chạy Unit Tests...
echo [AI] Lưu log cho AI analysis...

:: Tạo thư mục logs
if not exist "TestResults" mkdir "TestResults"

:: Tạo AI analysis log header
echo ======================================== > "TestResults\ai-analysis-log.txt"
echo    UNIT TEST LOG FOR AI ANALYSIS >> "TestResults\ai-analysis-log.txt"
echo ======================================== >> "TestResults\ai-analysis-log.txt"
echo Test Run Time: %date% %time% >> "TestResults\ai-analysis-log.txt"
echo Test Type: Unit Tests (Safe, No System Impact) >> "TestResults\ai-analysis-log.txt"
echo Target: Master-Slave Pattern Fix Verification >> "TestResults\ai-analysis-log.txt"
echo ======================================== >> "TestResults\ai-analysis-log.txt"
echo. >> "TestResults\ai-analysis-log.txt"

:: Chạy tests với detailed output và save log
dotnet test AutoTrans.UnitTests.csproj ^
    --configuration Debug ^
    --logger "console;verbosity=detailed" ^
    --logger "trx;LogFileName=test-results.trx" ^
    --results-directory "TestResults" ^
    --collect:"XPlat Code Coverage" >> "TestResults\ai-analysis-log.txt" 2>&1

set "TEST_EXIT_CODE=%ERRORLEVEL%"

echo.
echo ========================================
echo           KẾT QUẢ
echo ========================================

if %TEST_EXIT_CODE% equ 0 (
    echo ✅ TẤT CẢ TESTS PASSED
    echo 🎉 Master-Slave pattern fix hoạt động đúng!
    echo 💡 Logic shortcut capture đã được verify
    echo. >> "TestResults\ai-analysis-log.txt"
    echo ======== FINAL RESULT ======== >> "TestResults\ai-analysis-log.txt"
    echo STATUS: ALL TESTS PASSED >> "TestResults\ai-analysis-log.txt"
    echo CONCLUSION: Master-Slave pattern fix is working correctly >> "TestResults\ai-analysis-log.txt"
) else (
    echo ❌ MỘT SỐ TESTS FAILED
    echo 🔍 Cần kiểm tra logic trong code
    echo 💡 Xem chi tiết lỗi ở trên
    echo. >> "TestResults\ai-analysis-log.txt"
    echo ======== FINAL RESULT ======== >> "TestResults\ai-analysis-log.txt"
    echo STATUS: SOME TESTS FAILED >> "TestResults\ai-analysis-log.txt"
    echo CONCLUSION: Issues found in Master-Slave pattern implementation >> "TestResults\ai-analysis-log.txt"
    echo ACTION NEEDED: Review failed test details above >> "TestResults\ai-analysis-log.txt"
)

echo.
echo 📊 THỐNG KÊ:
echo - Thời gian chạy: Vài giây (vs FlaUI: vài phút)
echo - Ảnh hưởng hệ thống: Không (vs FlaUI: làm hỏng mouse)
echo - Độ tin cậy: Cao (vs FlaUI: không ổn định)
echo.
echo 🤖 AI ANALYSIS LOG: TestResults\ai-analysis-log.txt
echo 📄 DETAILED RESULTS: TestResults\test-results.trx
echo.

if %TEST_EXIT_CODE% neq 0 (
    echo 🔧 CÁCH DEBUG:
    echo 1. Xem chi tiết lỗi ở output trên
    echo 2. Mở Visual Studio để debug test cụ thể
    echo 3. Kiểm tra logic trong ViewModel
    echo.
)

pause
exit /b %TEST_EXIT_CODE%
