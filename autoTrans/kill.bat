@echo off
setlocal enabledelayedexpansion
title autoTrans Enterprise - Build - Run
chcp 65001 >nul

:: Tắt các tiến trình nếu đang chạy
echo [KILL] Dang tat tien trinh neu dang chay...
taskkill /f /im autoTrans.exe >nul 2>&1
taskkill /f /im dotnet.exe >nul 2>&1
:: Kill process theo tên window title (backup method)
taskkill /f /fi "WINDOWTITLE eq autoTrans Enterprise MVVM*" >nul 2>&1
:: Chờ lâu hơn để đảm bảo ứng dụng đã đóng hoàn toàn
ping -n 4 127.0.0.1 >nul
exit

