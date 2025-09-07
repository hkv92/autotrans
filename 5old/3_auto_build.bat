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

echo =================================================
echo =                   AUTO BUILD                  =
echo =================================================
echo.


REM Kiem tra thu muc build co ton tai khong
if not exist "build" (
    echo [DETECT] Thu muc build khong ton tai Can full build.
    call "2_full_build.bat"
	pause
    exit
)

REM Kiem tra cache CMake co bi hong khong
if not exist "build\CMakeCache.txt" (
    echo [DETECT] CMake cache khong ton tai Can full build.
    call "2_full_build.bat"
	pause
    exit
)

REM Kiem tra CMakeLists.txt co ton tai khong
if not exist "CMakeLists.txt" (
    echo [ERROR] File CMakeLists.txt KHONG TON TAI!
    pause
    exit
)

REM Lay thoi gian CMakeLists.txt
chcp 1258 >nul
for /f "usebackq delims=" %%i in (`powershell -NoProfile -Command "(Get-Item 'CMakeLists.txt').LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')"`) do set "CMAKE_TIME=%%i"
echo [INFO] CMakeLists TIME: !CMAKE_TIME!
chcp 65001 >nul

REM Kiem tra file last_build_time.txt co ton tai khong
if not exist "last_build_time.txt" (
    echo File last_build_time.txt KHONG TON TAI can FULL BUILD!
	call "2_full_build.bat"
	pause
	exit
)

REM Lay thoi gian LAST BUILD TIME
set /p LAST_BUILD_TIME=<last_build_time.txt
echo [INFO] LAST BUILD TIME: !LAST_BUILD_TIME!
echo.

REM Su dung PowerShell de so sanh thoi gian CMakeLists.txt và LAST BUILD TIME
chcp 1258 >nul
powershell -Command "& {$lastBuild = Get-Date '!LAST_BUILD_TIME!'; $cmake = Get-Item 'CMakeLists.txt'; if ($cmake.LastWriteTime -gt $lastBuild) {exit 1} else {exit 0}}"
if %ERRORLEVEL% equ 1 (
	echo CMakeLists.txt THAY DOI can FULL BUILD
	chcp 65001 >nul
	call "2_full_build.bat"
	pause
	exit
)
echo CMakeLists.txt KHONG THAY DOI

:: ===================================================
::            KIEM TRA THAY DOI FILE
:: ===================================================

REM Tat cac tien trinh neu dang chay (tranh file lock)
echo [PROCESS] TAT TAT CA TIEN TRINH!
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

echo [SCAN] KIEM TRA CHINH SUA FILE!
REM Quet file thay doi bang PowerShell
chcp 1258 >nul
powershell -Command "& {$lastBuild = Get-Date '!LAST_BUILD_TIME!'; $changed = @(); Get-ChildItem -Recurse -Include *.cpp,*.h,*.hpp,*.ui,*.qrc -Exclude *old* | Where-Object {$_.DirectoryName -notmatch '\\build\\|\\\.git\\|old'} | Where-Object {$_.LastWriteTime -gt $lastBuild} | ForEach-Object {$changed += $_.FullName.Replace((Get-Location).Path + '\', '')}; if ($changed.Count -eq 0) {exit 1} else {Write-Host ('[FOUND] ' + $changed.Count + ' file source da thay doi:'); $changed | ForEach-Object {Write-Host ('  - ' + $_)}; exit 0}}"

REM Kiem tra ket qua PowerShell
if %ERRORLEVEL% equ 1 (
    echo [INFO] DU AN KHONG CO THAY DOI!
    if exist "build\Debug\autoTrans.exe" (
        echo [INFO] Chay: build\Debug\autoTrans.exe
		chcp 65001 >nul
        start "" "build\Debug\autoTrans.exe"
		exit
	) else (
        echo [ERROR] File "build\Debug\autoTrans.exe" khong ton tai BUILD LAI
		chcp 65001 >nul
    )
)


echo [BUILD] DU AN CO THAY DOI - BUILD FILE CUC BO!
:: ===================================================
::       TU DONG TIM KIEM PHIEN BAN QT PHU HOP
:: ===================================================

set "QT_BASE_PATH="
set "QT_VERSIONS_FOUND=0"

echo [SCAN] Dang quet cac phien ban Qt de su dung cho build...
:: Su dung phuong phap quet thu muc an toan hon de tranh loi he thong
for /f "usebackq delims=" %%d in (`dir /b /ad "C:\Qt\6.*" 2^>nul`) do (
    set /a "QT_VERSIONS_FOUND+=1"
    
    set "CURRENT_FOUND_PATH=C:\Qt\%%d"
    echo   [FOUND] Qt version: !CURRENT_FOUND_PATH!
    
    :: Luon ghi de de lay phien ban moi nhat.
    set "QT_BASE_PATH=!CURRENT_FOUND_PATH!"
)

if %QT_VERSIONS_FOUND% == 0 (
    echo.
    echo [LOI] Khong tim thay bat ky phien ban Qt nao trong C:\Qt.
    echo [ACTION] Vui long chay script kiem tra moi truong truoc.
    echo.
    pause
    exit /b 1
)

set "QT_VERSION_NAME=%QT_BASE_PATH:C:\Qt\=%"
echo [SELECTED] Se su dung Qt phien ban %QT_VERSION_NAME% cho build.
echo.

:: ===================================================
::                TIEN HANH BUILD
:: ===================================================

REM Thiet lap duong dan Qt da tim duoc mot cach tu dong
set "CMAKE_PREFIX_PATH=%QT_BASE_PATH%\msvc2022_64"

REM Chi build, khong configure lai (nhanh hon)
echo ====================================================
echo 		[BUILD] DANG THUC HIEN BUILD CUC BO!
echo ====================================================
echo.

REM Build voi parallel processing de nhanh hon
cmake --build build --config Debug --parallel 8

REM Kiem tra ket qua build
if %ERRORLEVEL% neq 0 (
    echo.
    echo ==================================================
    echo	        BUILD CUC BO THAT BAI           
    echo ==================================================
    echo [LOI] BUID CUC BO THAT BAI!
    echo.
    pause
    exit
)

echo =======================================================
echo				BUILD CUC BO THANH CONG         
echo =======================================================
echo [SUCCESS] Chi build nhung file thay doi.
echo [INFO] Chay: build\Debug\AutoTranslate.exe

REM Kiem tra file exe co ton tai khong
if not exist "build\Debug\autoTrans.exe" (
    echo [ERROR] Khong tim thay file autoTrans.exe!
    echo [CHECK] Duong dan: build\Debug\autoTrans.exe
    echo [SUGGEST] Build co the chua hoan tat hoac bi loi.
    pause
    exit /b 1
)

REM Khoi chay app tu dong sau khi build thanh cong
echo [AUTO-RUN] Dang khoi chay autoTrans...
start "" "build\Debug\autoTrans.exe"

REM Cap nhat timestamp build thanh cong
powershell -Command "Get-Date -Format 'yyyy-MM-dd HH:mm:ss' | Out-File -FilePath 'last_build_time.txt' -Encoding ASCII -NoNewline"
echo [SUCCESS] Da cap nhat thoi gian build cuoi cung thanh cong
echo.

REM Tat console ngay (khong doi)
exit
