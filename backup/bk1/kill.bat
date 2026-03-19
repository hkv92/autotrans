@echo off
title Process Killer

echo Dang tim va dung cac tien trinh...
echo.

taskkill /F /IM cscript.exe
echo - Da dung cscript.exe

taskkill /F /IM wscript.exe
echo - Da dung wscript.exe

taskkill /F /IM chromedriver.exe
echo - Da dung chromedriver.exe

taskkill /F /IM chrome.exe
echo - Da dung chrome.exe
echo.
echo Hoan thanh Tat ca cac tien trinh da duoc dung
exit