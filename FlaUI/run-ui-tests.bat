@echo off
echo ========================================
echo    AutoTrans UI Test Runner
echo ========================================
echo.

REM Set working directory to script location
cd /d "%~dp0"

REM Check if AutoTrans.exe exists
set "APP_PATH=..\autoTrans\bin\Debug\net8.0-windows\autoTrans.exe"
if not exist "%APP_PATH%" (
    echo ❌ ERROR: AutoTrans.exe not found at: %APP_PATH%
    echo Please build the application first using: 2-auto-build.bat
    echo.
    pause
    exit /b 1
)

echo ✅ Found AutoTrans.exe at: %APP_PATH%
echo.

REM Build test project
echo 🔨 Building UI Test Project...
dotnet build AutoTrans.UITests\AutoTrans.UITests.csproj --configuration Debug --verbosity minimal
if %ERRORLEVEL% neq 0 (
    echo ❌ ERROR: Failed to build UI test project
    pause
    exit /b 1
)
echo ✅ UI Test project built successfully
echo.

REM Create test directories
echo 📁 Creating test directories...
if not exist "AutoTrans.UITests\Screenshots" mkdir "AutoTrans.UITests\Screenshots"
if not exist "AutoTrans.UITests\TestResults" mkdir "AutoTrans.UITests\TestResults"
if not exist "AutoTrans.UITests\Logs" mkdir "AutoTrans.UITests\Logs"
echo ✅ Test directories created
echo.

REM Set test parameters
set "TEST_RESULTS_DIR=AutoTrans.UITests\TestResults"
set "LOG_FILE=%TEST_RESULTS_DIR%\test-results-%date:~-4,4%%date:~-10,2%%date:~-7,2%-%time:~0,2%%time:~3,2%%time:~6,2%.trx"

REM Clean log file name (remove spaces)
set "LOG_FILE=%LOG_FILE: =0%"

echo 🧪 Running UI Tests...
echo Test Results will be saved to: %LOG_FILE%
echo.

REM Run tests with detailed logging
dotnet test AutoTrans.UITests\AutoTrans.UITests.csproj ^
    --configuration Debug ^
    --logger "trx;LogFileName=%LOG_FILE%" ^
    --logger "console;verbosity=detailed" ^
    --results-directory "%TEST_RESULTS_DIR%" ^
    --collect:"XPlat Code Coverage" ^
    --settings AutoTrans.UITests\test.runsettings

set "TEST_EXIT_CODE=%ERRORLEVEL%"

echo.
echo ========================================
if %TEST_EXIT_CODE% equ 0 (
    echo ✅ ALL TESTS PASSED!
    echo.
    echo 📊 Test Results: %LOG_FILE%
    echo 📸 Screenshots: AutoTrans.UITests\Screenshots\
    echo 📝 Logs: AutoTrans.UITests\Logs\
) else (
    echo ❌ SOME TESTS FAILED!
    echo.
    echo 📊 Test Results: %LOG_FILE%
    echo 📸 Screenshots: AutoTrans.UITests\Screenshots\
    echo 📝 Logs: AutoTrans.UITests\Logs\
    echo.
    echo Please check the test results and logs for details.
)
echo ========================================
echo.

REM Ask if user wants to open test results
set /p "OPEN_RESULTS=Open test results folder? (y/n): "
if /i "%OPEN_RESULTS%"=="y" (
    explorer "%TEST_RESULTS_DIR%"
)

REM Ask if user wants to open screenshots
set /p "OPEN_SCREENSHOTS=Open screenshots folder? (y/n): "
if /i "%OPEN_SCREENSHOTS%"=="y" (
    explorer "AutoTrans.UITests\Screenshots"
)

echo.
echo Press any key to exit...
pause >nul

exit /b %TEST_EXIT_CODE%
