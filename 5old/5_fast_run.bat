@echo off
title 
chcp 65001 >nul
color f0
:: Kiểm tra quyền quản trị
net session >nul 2>&1
if %errorlevel% neq 0 (
	taskkill /f /im cmake.exe 2>nul
	taskkill /f /im cl.exe 2>nul
	taskkill /f /im msbuild.exe 2>nul
	taskkill /f /im ninja.exe 2>nul
	taskkill /f /im link.exe 2>nul
	taskkill /f /im devenv.exe 2>nul
	taskkill /f /im qtcreator.exe 2>nul
	taskkill /f /im AutoTranslate.exe 2>nul
	:: Chờ một chút để đảm bảo ứng dụng đã đóng hoàn toàn
	ping -n 2 127.0.0.1 >nul
	
	:: Chạy lại với quyền Administrator
    powershell -Command "Start-Process '%~dp0build\Debug\AutoTranslate.exe' -Verb RunAs"
) else (
    :: Đã có quyền quản trị, chạy trực tiếp
    start "" "build\Debug\AutoTranslate.exe"
) 