@echo off
setlocal enabledelayedexpansion
chcp 65001 >nul
echo ===================================================
echo =         AUTOTRANS MODERN BUILD SYSTEM         =
echo ===================================================

:: Tắt các tiến trình đang chạy
echo [TẮT] Đang tắt tiến trình AutoTrans...
taskkill /f /im AutoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
:: Chờ để đảm bảo ứng dụng đã đóng hoàn toàn
ping -n 2 127.0.0.1 >nul
exit