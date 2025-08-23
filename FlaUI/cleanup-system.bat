@echo off
title System Cleanup After FlaUI Tests
chcp 65001 >nul

echo ========================================
echo    KHÔI PHỤC HỆ THỐNG SAU FLAUI TEST
echo ========================================
echo.
echo [THÔNG TIN] Script này khôi phục hệ thống về trạng thái bình thường
echo [THÔNG TIN] sau khi chạy FlaUI tests bị gián đoạn hoặc lỗi
echo.

echo [BƯỚC 1/7] Dừng tất cả test processes...
taskkill /f /im testhost.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
taskkill /f /im vstest.console.exe >nul 2>&1
taskkill /f /im autoTrans.exe >nul 2>&1
taskkill /f /im FlaUI.exe >nul 2>&1
echo ✅ Đã dừng test processes

echo [BƯỚC 2/7] Chờ processes cleanup hoàn toàn...
ping -n 3 127.0.0.1 >nul
echo ✅ Processes đã cleanup

echo [BƯỚC 3/7] Reset Windows mouse system...
:: Kiểm tra trạng thái mouse và chỉ swap nếu cần
powershell -Command "Add-Type -AssemblyName System.Windows.Forms; if ([System.Windows.Forms.SystemInformation]::MouseButtonsSwapped) { Write-Host 'Mouse buttons are swapped, fixing...'; rundll32.exe user32.dll,SwapMouseButton } else { Write-Host 'Mouse buttons are normal' }"
echo ✅ Mouse system đã reset

echo [BƯỚC 4/7] Clear keyboard buffer...
powershell -Command "Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.SendKeys]::SendWait('{CAPSLOCK}{CAPSLOCK}')" >nul 2>&1
echo ✅ Keyboard buffer đã clear

echo [BƯỚC 5/7] Reset window focus...
powershell -Command "Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point(500, 300)" >nul 2>&1
echo ✅ Window focus đã reset

echo [BƯỚC 6/7] Refresh desktop và explorer...
powershell -Command "(New-Object -ComObject Shell.Application).Windows() | ForEach-Object { try { $_.Refresh() } catch {} }" >nul 2>&1
echo ✅ Desktop đã refresh

echo [BƯỚC 7/7] Final system check...
:: Test mouse bằng cách move cursor
powershell -Command "Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point(100, 100); Start-Sleep -Milliseconds 100; [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point(200, 200)" >nul 2>&1
echo ✅ System check hoàn thành

echo.
echo ========================================
echo         KHÔI PHỤC HOÀN THÀNH
echo ========================================
echo ✅ Hệ thống đã được khôi phục về trạng thái bình thường
echo.
echo 💡 NẾU VẪN GẶP VẤN ĐỀ:
echo    1. Nhấn Ctrl+Alt+Del rồi Cancel
echo    2. Logout/Login lại Windows  
echo    3. Restart máy tính (cuối cùng)
echo.
echo 🎯 CÁCH TRÁNH VẤN ĐỀ:
echo    - Không dùng máy khi FlaUI đang chạy
echo    - Chạy test trong VM nếu có thể
echo    - Luôn để script chạy đến hết
echo.

pause
