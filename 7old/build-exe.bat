@echo off
setlocal enabledelayedexpansion
chcp 65001 >nul
echo 🏗️  AUTOTRANS BUILD EXE
echo.

:: Tắt các tiến trình đang chạy
echo 🔄 Tắt tiến trình...
taskkill /f /im AutoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
ping -n 2 127.0.0.1 >nul

:: Xóa files cũ
echo 🧹 Dọn dẹp files cũ...
if exist "logs\build.log" del "logs\build.log" >nul 2>&1
if exist "logs\test.log" del "logs\test.log" >nul 2>&1
for %%f in (autoTrans_*_wpftmp.csproj) do (
    if exist "%%f" del "%%f" >nul 2>&1
)

:: Clean và restore
dotnet clean --verbosity quiet >nul 2>&1
dotnet nuget locals all --clear >nul 2>&1

echo 📦 Đang khôi phục gói...
dotnet restore --verbosity minimal >nul 2>&1
if errorlevel 1 (
    echo ❌ Restore thất bại!
    exit /b 1
)

:: Kiểm tra packages quan trọng
if not exist "%USERPROFILE%\.nuget\packages\communitytoolkit.mvvm" (
    echo 🔄 Retry restore...
    dotnet restore --force --verbosity minimal >nul 2>&1
    if errorlevel 1 (
        echo ❌ Restore thất bại!
        exit /b 1
    )
)

echo 🚀 PHIÊN BẢN CHÍNH THỨC

:: Chạy thẳng RELEASE BUILD - không cần menu
goto RELEASE_BUILD

:DEBUG_BUILD
echo 🔧 DEBUG BUILD
if not exist logs mkdir logs >nul 2>&1
chcp 1258 >nul
powershell "dotnet build --configuration Debug --verbosity minimal 2>&1 | Tee-Object -FilePath logs/build.log"
chcp 65001 >nul
goto CHECK_BUILD_RESULT

:RELEASE_BUILD
echo 🔄 Đang tạo file EXE...

:: Clean files cũ và chuẩn bị publish
if not exist "publish" mkdir "publish" >nul 2>&1
if not exist "publish\installer" mkdir "publish\installer" >nul 2>&1
:: Xóa files trong publish (giữ lại thư mục installer)
for %%f in ("publish\*") do (
    if not "%%~nxf"=="installer" del /q "%%f" >nul 2>&1
)
:: Xóa files trong publish\installer
if exist "publish\installer\*" del /q "publish\installer\*" >nul 2>&1
if not exist logs mkdir logs >nul 2>&1
chcp 1258 >nul
dotnet publish --configuration Release --output ./publish --self-contained true --verbosity quiet > logs/build.log 2>&1
chcp 65001 >nul
goto CHECK_PUBLISH_RESULT

:CHECK_BUILD_RESULT
if errorlevel 1 (
    echo ❌ BUILD THẤT BẠI
    echo 💡 Kiểm tra lỗi compile ở trên
    exit /b 1
)

:: Kiểm tra file executable có tồn tại không (DEBUG)
set "EXE_PATH=bin\Debug\net8.0-windows\autoTrans.exe"
if not exist "%EXE_PATH%" (
    echo ❌ Không tìm thấy file autoTrans.exe!
    echo 📁 Đường dẫn: %CD%\%EXE_PATH%
    exit /b 1
)
goto SUCCESS_DEBUG

:CHECK_PUBLISH_RESULT
if errorlevel 1 (
    echo ❌ PUBLISH THẤT BẠI
    echo 💡 Kiểm tra lỗi ở trên
    exit /b 1
)

:: Kiểm tra single-file EXE có tồn tại không (RELEASE)
set "EXE_PATH=publish\autoTrans.exe"
if not exist "%EXE_PATH%" (
    echo ❌ Không tìm thấy single-file autoTrans.exe!
    echo 📁 Đường dẫn: %CD%\%EXE_PATH%
    exit /b 1
)
goto SUCCESS_RELEASE

:SUCCESS_DEBUG
echo ✅ DEBUG BUILD THÀNH CÔNG!
echo 📁 %CD%\%EXE_PATH%
echo 🔧 Development mode - Full logging
echo 📊 ~25MB (multi-file)
echo.
echo 🚀 Khởi chạy autoTrans Debug...
goto RUN_APP

:SUCCESS_RELEASE
echo ✅ Build thành công!
for %%F in ("%EXE_PATH%") do (
    set /a "size_mb=%%~zF/1024/1024"
    echo 📦 App: %%~nxF - !size_mb! MB
)

:: ===== INNO SETUP INSTALLER BUILD =====
echo 🔄 Đang build installer đợi chút nhé...
echo ........................................

:: Kiểm tra Inno Setup
set "INNO_PATH="
if exist "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" (
    set "INNO_PATH=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
) else if exist "C:\Program Files\Inno Setup 6\ISCC.exe" (
    set "INNO_PATH=C:\Program Files\Inno Setup 6\ISCC.exe"
) else (
    echo ❌ Inno Setup không tìm thấy - bỏ qua installer
    goto RUN_APP
)

:: Tạo thư mục output và build installer (ẩn output)
if not exist "publish\installer" mkdir "publish\installer"
"!INNO_PATH!" "autoTrans.iss" > nul 2>&1

if !ERRORLEVEL! EQU 0 (
    echo ✅ INSTALLER BUILD THÀNH CÔNG!
    for %%F in ("publish\installer\autoTrans.exe") do (
        set /a "installer_size_mb=%%~zF/1024/1024"
        echo 📦 Installer: %%~nxF - !installer_size_mb! MB
    )
) else (
    echo ❌ Installer build thất bại
)
exit