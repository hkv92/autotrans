@echo off
:: ========================================
:: TẠO SHORTCUT CHO FILE VBS
:: ========================================
:: Tự động tạo shortcut cho file VBS trong TOÀN BỘ cây thư mục (RECURSIVE)
:: - Scan tất cả thư mục con để tìm file .vbs
:: - LUÔN HỎI XÁC NHẬN trước khi tạo shortcut (kể cả 1 file)

:: Thiết lập UTF-8 cho console
chcp 65001 >nul 2>&1
setlocal enabledelayedexpansion

:: Lấy thư mục hiện tại
set "currentDir=%~dp0"
set "currentDir=%currentDir:~0,-1%"

echo 🔍 Tim file build*.vbs...
echo 📁 %currentDir%

:: Khởi tạo biến đếm và mảng
set count=0
set "vbsFiles="
set "vbsNames="

:: Liệt kê build*.vbs bằng PowerShell, BỎ QUA mọi thư mục ẩn trong đường dẫn
set "listFile=%temp%\build_list_%RANDOM%.txt"
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$root = (Resolve-Path '%currentDir%').Path;" ^
  "$items = Get-ChildItem -Path $root -Filter 'build*.vbs' -Recurse -File -ErrorAction SilentlyContinue;" ^
  "$result = foreach($f in $items){ $dir = $f.Directory; $skip=$false; while($dir -ne $null -and $dir.FullName.StartsWith($root)){ if(($dir.Attributes -band [IO.FileAttributes]::Hidden) -ne 0){ $skip=$true; break } $dir = $dir.Parent }; if(-not $skip){ $f.FullName } };" ^
  "$result | Set-Content -Encoding UTF8 '%listFile%';"

:: Nạp danh sách vào mảng
for /f "usebackq delims=" %%f in ("%listFile%") do (
    set "fullPath=%%f"
    set "relativePath=!fullPath:%currentDir%\=!"
    set /a count+=1
    set "vbsFiles[!count!]=!relativePath!"
    set "vbsNames[!count!]=%%~nxf"
)

:: Xoá file tạm
if exist "%listFile%" del /f /q "%listFile%" >nul 2>&1

:: Xử lý theo số lượng file build*.vbs tìm được
if !count!==0 (
    echo ❌ Không tìm thấy file build*.vbs
    pause >nul
    exit /b 1
)

:: Hiển thị danh sách file tìm được
echo ✅ Tìm thấy !count! file:
echo.
for /l %%i in (1,1,!count!) do (
    echo   %%i. !vbsFiles[%%i]!
)
echo.

:: Tạo choice options dựa trên số lượng file
set "choiceOptions="
for /l %%i in (1,1,!count!) do (
    set "choiceOptions=!choiceOptions!%%i"
)

:: Sử dụng choice command - nhấn số và thực thi ngay
choice /c !choiceOptions! /n /m "🎯 Chọn (1-!count!): "
set "userChoice=!errorlevel!"

:: Lựa chọn hợp lệ (choice command tự động validate)
call set "selectedFile=%%vbsFiles[!userChoice!]%%"
call set "selectedName=%%vbsNames[!userChoice!]%%"
echo ✅ Chọn: !selectedFile!
echo 🔧 Tạo shortcut...

:createShortcut
:: Tạo tên shortcut từ tên file (bỏ .vbs)
for %%f in ("!selectedName!") do set "shortcutName=%%~nf"

:: Tạo shortcut bằng PowerShell
set "desktopPath=C:\Users\hokha\Máy tính"
set "shortcutPath=%desktopPath%\!shortcutName!.lnk"
set "targetVbs=%currentDir%\!selectedFile!"

:: Kiểm tra file VBS có tồn tại không
if not exist "!targetVbs!" (
    echo ❌ File không tồn tại: !targetVbs!
    pause >nul
    exit /b 1
)

:: PowerShell command để tạo shortcut
powershell -NoProfile -ExecutionPolicy Bypass -Command "& {try {$ws=New-Object -ComObject WScript.Shell; $s=$ws.CreateShortcut('%shortcutPath%'); $s.TargetPath='wscript.exe'; $s.Arguments='\"!targetVbs!\" silent'; $s.WorkingDirectory='%currentDir%'; $s.Description='!shortcutName! (Silent Mode)'; $s.IconLocation='shell32.dll,16'; $s.WindowStyle=1; $s.Save(); Write-Host '[OK] Shortcut created successfully'} catch {Write-Host '[ERROR] Failed to create shortcut: ' $_.Exception.Message; exit 1}}"

if !errorlevel! neq 0 (
    echo ❌ Lỗi tạo shortcut!
    pause >nul
    exit /b 1
)

:: Thông báo hoàn thành
echo.
echo ✅ Tạo thành công: !shortcutName!.lnk
echo 📁 Vị trí: C:\Users\hokha\Máy tính
echo.
exit /b 0
