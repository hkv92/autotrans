@echo off
:: ========================================
:: TẠO SHORTCUT CHO FILE VBS
:: ========================================
chcp 65001 >nul 2>&1
setlocal enabledelayedexpansion

set "scriptDir=%~dp0"
set "scriptDir=%scriptDir:~0,-1%"
set "desktopPath=C:\Users\hokha\Máy tính"

echo.
echo 🔍 Tim file build*.vbs va git*.vbs trong: %scriptDir%
echo.

:: Tìm file bằng dir command - đơn giản nhất
set count=0

:: Tìm build*.vbs
for /f "delims=" %%f in ('dir /b /s "%scriptDir%\build*.vbs" 2^>nul') do (
    set /a count+=1
    set "fullPath[!count!]=%%f"
    
    :: Tính relative path
    set "relPath=%%f"
    set "relPath=!relPath:%scriptDir%\=!"
    set "vbsFiles[!count!]=!relPath!"
    
    :: Lấy tên file
    for %%n in ("%%f") do set "vbsNames[!count!]=%%~nxn"
)

:: Tìm git*.vbs
for /f "delims=" %%f in ('dir /b /s "%scriptDir%\git*.vbs" 2^>nul') do (
    set /a count+=1
    set "fullPath[!count!]=%%f"
    
    :: Tính relative path
    set "relPath=%%f"
    set "relPath=!relPath:%scriptDir%\=!"
    set "vbsFiles[!count!]=!relPath!"
    
    :: Lấy tên file
    for %%n in ("%%f") do set "vbsNames[!count!]=%%~nxn"
)

:: Kiểm tra kết quả
if !count!==0 (
    echo ❌ Khong tim thay file build*.vbs va git*.vbs
    echo.
    pause
    exit /b 1
)

:: Hiển thị danh sách
echo ✅ Tim thay !count! file:
echo.
for /l %%i in (1,1,!count!) do (
    echo   %%i. !vbsFiles[%%i]!
)
echo.

:: Tạo choice string
set "choices="
for /l %%i in (1,1,!count!) do (
    set "choices=!choices!%%i"
)

:: Cho user chọn
choice /c !choices! /n /m "🎯 Chon (1-!count!): "
set "selected=!errorlevel!"

:: Lấy file được chọn
call set "selectedPath=%%fullPath[!selected!]%%"
call set "selectedRel=%%vbsFiles[!selected!]%%"
call set "selectedName=%%vbsNames[!selected!]%%"

echo.
echo ✅ Chon: !selectedRel!
echo.

:: Tạo tên shortcut (bỏ .vbs)
for %%f in ("!selectedName!") do set "shortcutName=%%~nf"
set "shortcutPath=%desktopPath%\!shortcutName!.lnk"

echo 🔧 Tao shortcut: !shortcutName!.lnk
echo.

:: Tạo shortcut bằng PowerShell inline
powershell -NoProfile -Command "$ws = New-Object -ComObject WScript.Shell; $s = $ws.CreateShortcut('%shortcutPath%'); $s.TargetPath = 'wscript.exe'; $s.Arguments = '\"%selectedPath%\" silent'; $s.WorkingDirectory = '%scriptDir%'; $s.Description = '!shortcutName! (Silent Mode)'; $s.IconLocation = 'shell32.dll,16'; $s.Save()" 2>nul

if !errorlevel! neq 0 (
    echo ❌ Loi tao shortcut!
    pause
    exit /b 1
)

echo ✅ Tao thanh cong: !shortcutName!.lnk
echo 📁 Vi tri: %desktopPath%
echo.
pause
exit /b 0
