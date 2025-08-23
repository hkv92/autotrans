@echo off
setlocal EnableDelayedExpansion
title AutoTrans - Environment Setup
chcp 65001 >nul

echo ===================================================
echo =                   AUTO  SETUP                   =
echo ===================================================
echo.

:start_check
:: Khởi tạo biến đếm phần mềm
set MISSING_COUNT=0
set MISSING_LIST=
set INSTALLED_COUNT=0
set INSTALLED_LIST=
set AUTO_INSTALL_COUNT=0
set AUTO_INSTALL_LIST=

echo ===================================================
echo =           PHẦN 1: CÀI ĐẶT TỰ ĐỘNG             =
echo ===================================================
echo.


:: Kiểm tra Winget (bắt buộc phải có trước)
echo [CHECK] Đang kiểm tra Winget...
winget --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [CRITICAL] Winget chưa có sẵn - BẮT BUỘC để cài các phần mềm khác!
    echo [ACTION] Đang mở Microsoft Store để cài App Installer...
    start ms-windows-store://pdp/?productid=9NBLGGH4NNS1
    echo [MANUAL] Vui lòng cài App Installer từ Store và chạy lại script
    echo [INFO] Script sẽ dừng lại để đợi bạn cài Winget
    pause
    goto :end
) else (
    for /f "tokens=*" %%a in ('winget --version 2^>nul') do (
        echo [OK] Winget: %%a
    )
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! WINGET
)

:: Kiểm tra Windows & Office Activator
echo [CHECK] Đang kiểm tra Windows & Office Activator...

:: Kiểm tra thư mục activate-win-office trước
if exist "C:\activate-win-office\auto-activate.cmd" (
    echo [FOUND] Đã có activate-win-office tại C:\activate-win-office
    echo [ACTIVATE] Đang chạy auto-activate.cmd với quyền quản trị...

    :: Chạy auto-activate.cmd với quyền admin
	chcp 1258 >nul
    powershell -Command "Start-Process 'C:\activate-win-office\auto-activate.cmd' -Verb RunAs -Wait"
	chcp 65001 >nul

    if !errorlevel! equ 0 (
        echo [SUCCESS] Đã chạy Windows & Office Activator!
        set /a AUTO_INSTALL_COUNT+=1
        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! ACTIVATOR
    ) else (
        echo [INFO] Người dùng có thể đã hủy hoặc activator gặp lỗi
    )
) else (
    echo [MISSING] Windows & Office Activator chưa có sẵn
    echo [CLONE] Đang clone activate-win-office từ GitHub...

    :: Xóa thư mục cũ nếu có (nhưng không có auto-activate.cmd)
    if exist "C:\activate-win-office" rmdir /s /q "C:\activate-win-office" >nul 2>&1

    :: Clone repo về C:\activate-win-office
    git clone https://github.com/hkv92/activate-win-office.git "C:\activate-win-office" >nul 2>&1

    if !errorlevel! equ 0 (
        echo [CLONE] Clone activate-win-office thành công

        :: Tìm file auto-activate.cmd trong repo
        if exist "C:\activate-win-office\auto-activate.cmd" (
            echo [ACTIVATE] Đang chạy auto-activate.cmd với quyền quản trị...

            :: Chạy auto-activate.cmd với quyền admin
            powershell -Command "Start-Process 'C:\activate-win-office\auto-activate.cmd' -Verb RunAs -Wait"

            if !errorlevel! equ 0 (
                echo [SUCCESS] Đã kich hoạt Windows & Office
                set /a AUTO_INSTALL_COUNT+=1
                set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! ACTIVATOR
            ) else (
                echo [INFO] Người dùng có thể đã hủy hoặc activator gặp lỗi
            )
        ) else (
            echo [ERROR] Không tìm thấy auto-activate.cmd trong repo!
        )

        :: Giữ nguyên thư mục C:\activate-win-office (không xóa)
        echo [INFO] Thư mục activate-win-office được giữ tại C:\activate-win-office
    ) else (
        echo [ERROR] Không thể clone activate-win-office từ GitHub!
        echo [INFO] Kiểm tra kết nối mạng và Git đã được cài đặt
    )
)
pause
:: Kiểm tra EVKey (Bộ gõ tiếng Việt)
echo [CHECK] Đang kiểm tra EVKey...

:: Kiểm tra EVKey trong registry
reg query "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall" /s /f "EVKey" >nul 2>&1
if !errorlevel! equ 0 (
    echo [OK] EVKey đã có sẵn
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! EVKEY
) else (
    :: Kiểm tra trong thư mục Program Files
    if exist "%ProgramFiles%\EVKey\EVKey.exe" (
        echo [OK] EVKey đã có sẵn
        set /a INSTALLED_COUNT+=1
        set INSTALLED_LIST=!INSTALLED_LIST! EVKEY
    ) else (
        echo [MISSING] EVKey chưa được cài đặt!
        echo [AUTO-INSTALL] Đang tải và cài đặt EVKey...

        :: Kiểm tra thư mục EVKey và file EVKey64.exe trước
        if exist "C:\EVKey\EVKey64.exe" (
            echo [FOUND] Đã có EVKey64.exe tại C:\EVKey
            echo [INSTALL] Đang cài đặt EVKey từ file có sẵn...

            :: Chạy installer EVKey64.exe có sẵn
            "C:\EVKey\EVKey64.exe" /S

            :: Kiểm tra lại sau khi cài
            timeout /t 3 /nobreak >nul
            if exist "%ProgramFiles%\EVKey\EVKey.exe" (
                echo [SUCCESS] EVKey đã được cài đặt!
                set /a AUTO_INSTALL_COUNT+=1
                set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! EVKEY
            ) else (
                echo [ERROR] Cài đặt EVKey thất bại!
            )
        ) else (
            :: Không có file, tiến hành clone
            echo [CLONE] Đang clone EVKey từ GitHub...

            :: Xóa thư mục cũ nếu có (nhưng không có EVKey64.exe)
            if exist "C:\EVKey" rmdir /s /q "C:\EVKey" >nul 2>&1

            :: Clone repo về C:\EVKey
            git clone https://github.com/hkv92/EVKey.git "C:\EVKey" >nul 2>&1

            if !errorlevel! equ 0 (
                echo [CLONE] Clone EVKey thành công

                :: Tìm file installer trong repo
                if exist "C:\EVKey\EVKey64.exe" (
                    :: Chạy installer EVKey64.exe
                    echo [INSTALL] Đang cài đặt EVKey...
                    "C:\EVKey\EVKey64.exe" /S

                    :: Kiểm tra lại sau khi cài
                    timeout /t 3 /nobreak >nul
                    if exist "%ProgramFiles%\EVKey\EVKey.exe" (
                        echo [SUCCESS] EVKey đã được cài đặt!
                        set /a AUTO_INSTALL_COUNT+=1
                        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! EVKEY
                    ) else (
                        echo [ERROR] Cài đặt EVKey thất bại!
                    )
                ) else (
                    echo [ERROR] Không tìm thấy EVKey64.exe trong repo!
                )

                :: Giữ nguyên thư mục C:\EVKey (không xóa)
                echo [INFO] Thư mục EVKey được giữ tại C:\EVKey
            ) else (
                echo [ERROR] Không thể clone EVKey từ GitHub!
                echo [INFO] Kiểm tra kết nối mạng và Git đã được cài đặt
            )
        )
    )
)

:: Kiểm tra .NET 8 SDK
echo [CHECK] Đang kiểm tra .NET 8 SDK...

:: Dùng winget list và lọc kết quả
winget list --id Microsoft.DotNet.SDK.8 --exact | findstr /I "Microsoft .NET SDK" >nul

if !errorlevel! neq 0 (
    echo [MISSING] .NET 8 SDK chưa được cài đặt!
    echo [AUTO-INSTALL] Đang cài đặt .NET 8 SDK trong nền...

    winget install Microsoft.DotNet.SDK.8 --accept-package-agreements --accept-source-agreements --silent

    if !errorlevel! equ 0 (
        echo [SUCCESS] .NET 8 SDK đã được cài đặt!
        set /a AUTO_INSTALL_COUNT+=1
        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! DOTNET8
    ) else (
        echo [ERROR] Cài đặt .NET 8 SDK thất bại!
    )
) else (
    echo [OK] .NET 8 SDK đã có sẵn
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! DOTNET8
)

:: Kiểm tra Visual C++ Redistributable
echo [CHECK] Đang kiểm tra Visual C++ 2015-2022...

:: Dùng winget list và lọc kết quả
winget list --id Microsoft.VCRedist.2015+.x64 --exact | findstr /I "Microsoft Visual C++" >nul

if !errorlevel! neq 0 (
    echo [MISSING] Visual C++ 2015-2022 chưa được cài đặt!
    echo [AUTO-INSTALL] Đang cài đặt Visual C++ trong nền...
    winget install Microsoft.VCRedist.2015+.x64 --accept-package-agreements --accept-source-agreements --silent
    if !errorlevel! equ 0 (
        echo [SUCCESS] Visual C++ 2015-2022 đã được cài đặt!
        set /a AUTO_INSTALL_COUNT+=1
        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! VCREDIST
    ) else (
        echo [ERROR] Cài đặt Visual C++ thất bại!
    )
) else (
    echo [OK] Visual C++ 2015-2022 đã có sẵn
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! VCREDIST
)

:: Kiểm tra Chrome
echo [CHECK] Đang kiểm tra Google Chrome...

:: Dùng winget list và lọc kết quả
winget list --id Google.Chrome --exact | findstr /I "Google Chrome" >nul

if !errorlevel! neq 0 (
    echo [MISSING] Google Chrome chưa được cài đặt!
    echo [AUTO-INSTALL] Đang cài đặt Chrome trong nền...

    winget install Google.Chrome --accept-package-agreements --accept-source-agreements --silent

    if !errorlevel! equ 0 (
        echo [SUCCESS] Chrome đã được cài đặt!
        set /a AUTO_INSTALL_COUNT+=1
        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! CHROME
    ) else (
        echo [ERROR] Cài đặt Chrome thất bại!
    )
) else (
    echo [OK] Google Chrome đã có sẵn
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! CHROME
)

:: Kiểm tra CocCoc
echo [CHECK] Đang kiểm tra CocCoc Browser...

:: Dùng winget list và lọc kết quả
winget list --id CocCoc.CocCoc --exact | findstr /I "CocCoc" >nul

if !errorlevel! neq 0 (
    echo [MISSING] CocCoc Browser chưa được cài đặt!
    echo [AUTO-INSTALL] Đang cài đặt CocCoc trong nền...

    winget install CocCoc.CocCoc --accept-package-agreements --accept-source-agreements --silent

    if !errorlevel! equ 0 (
        echo [SUCCESS] CocCoc đã được cài đặt!
        set /a AUTO_INSTALL_COUNT+=1
        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! COCCOC
    ) else (
        echo [ERROR] Cài đặt CocCoc thất bại!
    )
) else (
    echo [OK] CocCoc Browser đã có sẵn
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! COCCOC
)

:: Kiểm tra Notepad++
echo [CHECK] Đang kiểm tra Notepad++...

:: Dùng winget list và lọc kết quả
winget list --id Notepad++.Notepad++ --exact | findstr /I "Notepad++" >nul

if !errorlevel! neq 0 (
    echo [MISSING] Notepad++ chưa được cài đặt!
    echo [AUTO-INSTALL] Đang cài đặt Notepad++ trong nền...

    winget install Notepad++.Notepad++ --accept-package-agreements --accept-source-agreements --silent

    if !errorlevel! equ 0 (
        echo [SUCCESS] Notepad++ đã được cài đặt!
        set /a AUTO_INSTALL_COUNT+=1
        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! NOTEPADPP
    ) else (
        echo [ERROR] Cài đặt Notepad++ thất bại!
    )
) else (
    echo [OK] Notepad++ đã có sẵn
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! NOTEPADPP
)

:: Kiểm tra Git
echo [CHECK] Đang kiểm tra Git...

:: Dùng winget list và lọc kết quả
winget list --id Git.Git --exact | findstr /I "Git" >nul

if !errorlevel! neq 0 (
    echo [MISSING] Git chưa được cài đặt!
    echo [AUTO-INSTALL] Đang cài đặt Git trong nền...

    winget install Git.Git --accept-package-agreements --accept-source-agreements --silent

    if !errorlevel! equ 0 (
        echo [SUCCESS] Git đã được cài đặt!
        set /a AUTO_INSTALL_COUNT+=1
        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! GIT
    ) else (
        echo [ERROR] Cài đặt Git thất bại!
    )
) else (
    echo [OK] Git đã có sẵn
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! GIT
)

:: Kiểm tra GitHub Desktop
echo [CHECK] Đang kiểm tra GitHub Desktop...

:: Dùng winget list và lọc kết quả
winget list --id GitHub.GitHubDesktop --exact | findstr /I "GitHub Desktop" >nul

if !errorlevel! neq 0 (
    echo [MISSING] GitHub Desktop chưa được cài đặt!
    echo [AUTO-INSTALL] Đang cài đặt GitHub Desktop trong nền...

    winget install GitHub.GitHubDesktop --accept-package-agreements --accept-source-agreements --silent

    if !errorlevel! equ 0 (
        echo [SUCCESS] GitHub Desktop đã được cài đặt!
        set /a AUTO_INSTALL_COUNT+=1
        set AUTO_INSTALL_LIST=!AUTO_INSTALL_LIST! GITHUB
    ) else (
        echo [ERROR] Cài đặt GitHub Desktop thất bại!
    )
) else (
    echo [OK] GitHub Desktop đã có sẵn
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! GITHUB
)

echo.
echo ===================================================
echo =           PHẦN 2: CÀI ĐẶT TÙY CHỌN             =
echo ===================================================
echo.

:: Kiểm tra Visual Studio Code (tùy chọn)
echo [CHECK] Đang kiểm tra Visual Studio Code...

:: Dùng winget list và lọc kết quả
winget list --id Microsoft.VisualStudioCode --exact | findstr /I "Visual Studio Code" >nul

if !errorlevel! neq 0 (
    echo [OPTIONAL] Visual Studio Code chưa được cài đặt
    set /a MISSING_COUNT+=1
    set MISSING_LIST=!MISSING_LIST! VSCODE
) else (
    echo [OK] Visual Studio Code đã có sẵn
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! VSCODE
)

echo.
echo ===================================================
echo =              KẾT QUẢ KIỂM TRA                 =
echo ===================================================

:: Hiển thị phần mềm tự động cài đặt
if %AUTO_INSTALL_COUNT% gtr 0 (
    echo [AUTO-INSTALLED] Đã tự động cài đặt %AUTO_INSTALL_COUNT% phần mềm:
    echo.
    for %%i in (%AUTO_INSTALL_LIST%) do (
        if "%%i"=="ACTIVATOR" (
            echo [✓] Windows & Office Activator - Kích hoạt hệ thống
        )
        if "%%i"=="EVKEY" (
            echo [✓] EVKey - Bộ gõ tiếng Việt
        )
        if "%%i"=="DOTNET8" (
            echo [✓] .NET 8 SDK - Bắt buộc cho AutoTrans
        )
        if "%%i"=="CHROME" (
            echo [✓] Google Chrome - Trình duyệt web
        )
        if "%%i"=="COCCOC" (
            echo [✓] CocCoc Browser - Trình duyệt Việt Nam
        )
        if "%%i"=="VCREDIST" (
            echo [✓] Visual C++ 2015-2022 - Runtime libraries
        )
        if "%%i"=="NOTEPADPP" (
            echo [✓] Notepad++ - Text editor
        )
        if "%%i"=="GIT" (
            echo [✓] Git - Quản lý source code
        )
        if "%%i"=="GITHUB" (
            echo [✓] GitHub Desktop - Git GUI client
        )
    )
    echo.
)

:: Hiển thị phần mềm đã cài đặt sẵn
if %INSTALLED_COUNT% gtr 0 (
    echo [ALREADY-INSTALLED] Đã có sẵn %INSTALLED_COUNT% phần mềm:
    echo.
    for %%i in (%INSTALLED_LIST%) do (
        if "%%i"=="WINGET" (
            echo [✓] Winget - Package manager
        )
        if "%%i"=="EVKEY" (
            echo [✓] EVKey - Bộ gõ tiếng Việt
        )
        if "%%i"=="DOTNET8" (
            echo [✓] .NET 8 SDK - Bắt buộc cho AutoTrans
        )
        if "%%i"=="CHROME" (
            echo [✓] Google Chrome - Trình duyệt web
        )
        if "%%i"=="COCCOC" (
            echo [✓] CocCoc Browser - Trình duyệt Việt Nam
        )
        if "%%i"=="VCREDIST" (
            echo [✓] Visual C++ 2015-2022 - Runtime libraries
        )
        if "%%i"=="NOTEPADPP" (
            echo [✓] Notepad++ - Text editor
        )
        if "%%i"=="GITHUB" (
            echo [✓] GitHub Desktop - Git GUI client
        )
        if "%%i"=="DOTNET8" (
            echo [✓] .NET 8 SDK - Bắt buộc cho AutoTrans
        )
        if "%%i"=="GIT" (
            echo [✓] Git - Quản lý source code
        )
        if "%%i"=="VSCODE" (
            echo [✓] Visual Studio Code
        )
        if "%%i"=="WINGET" (
            echo [✓] Winget - Package manager
        )
    )
    echo.
)

if %MISSING_COUNT% equ 0 (
    echo [SUCCESS] Tất cả phần mềm cần thiết đã được cài đặt!
    echo [READY] Môi trường đã sẵn sàng để build AutoTrans
    goto :end_success
)

echo [MISSING] Cần cài đặt %MISSING_COUNT% phần mềm:
echo.

:: Hiển thị danh sách phần mềm thiếu với số thứ tự (chỉ phần 2)
set ITEM_NUM=0
for %%i in (%MISSING_LIST%) do (
    set /a ITEM_NUM+=1
    if "%%i"=="DOTNET8" (
        echo [!ITEM_NUM!] .NET 8 SDK - Bắt buộc cho AutoTrans
    )
    if "%%i"=="GIT" (
        echo [!ITEM_NUM!] Git - Quản lý source code
    )
    if "%%i"=="VSCODE" (
        echo [!ITEM_NUM!] Visual Studio Code - Editor code (tùy chọn)
    )
    if "%%i"=="WINGET" (
        echo [!ITEM_NUM!] Winget - Package manager (cần cho cài tự động)
    )
)

echo.
echo ===================================================
echo =              LỰA CHỌN CÀI ĐẶT                 =
echo ===================================================
echo.
echo [A] - Cài đặt TẤT CẢ phần mềm thiếu
echo [S] - Cài đặt TỪNG PHẦN (chọn theo số)
echo [N] - Không cài đặt, bỏ qua
echo.
echo Nhấn A, S hoặc N (không cần Enter):
choice /c ASN /n
set INSTALL_CHOICE=%errorlevel%

if %INSTALL_CHOICE% equ 1 (
    echo A - Cài đặt tất cả
    goto :install_all
) else if %INSTALL_CHOICE% equ 2 (
    echo S - Cài đặt từng phần
    goto :install_selective
) else if %INSTALL_CHOICE% equ 3 (
    echo N - Bỏ qua
    goto :end_skip
)



:install_all
echo.
echo ===================================================
echo =              CÀI ĐẶT TẤT CẢ                   =
echo ===================================================
echo.
echo [ACTION] Đang cài đặt tất cả phần mềm thiếu...

for %%i in (%MISSING_LIST%) do (
    call :install_software %%i
)

echo.
echo [COMPLETE] Hoàn tất cài đặt tất cả phần mềm!
goto :recheck_after_install

:install_selective
echo.
echo ===================================================
echo =              CÀI ĐẶT TỪNG PHẦN                =
echo ===================================================
echo.

:selective_menu
echo Chọn phần mềm cần cài đặt:
echo.

:: Hiển thị menu với số thứ tự
set ITEM_NUM=0
for %%i in (%MISSING_LIST%) do (
    set /a ITEM_NUM+=1
    if "%%i"=="DOTNET8" (
        echo [!ITEM_NUM!] .NET 8 SDK - Bắt buộc cho AutoTrans
    )
    if "%%i"=="GIT" (
        echo [!ITEM_NUM!] Git - Quản lý source code
    )
    if "%%i"=="VSCODE" (
        echo [!ITEM_NUM!] Visual Studio Code - Editor code (tùy chọn)
    )
    if "%%i"=="WINGET" (
        echo [!ITEM_NUM!] Winget - Package manager (cần cho cài tự động)
    )
)

echo.
echo [0] - Hoàn tất và kiểm tra lại
echo.
echo Nhập số phần mềm cần cài (0-%ITEM_NUM%) và nhấn Enter:
set /p ITEM_CHOICE="> "

if "%ITEM_CHOICE%"=="0" (
    goto :recheck_after_install
)

:: Kiểm tra số hợp lệ
if %ITEM_CHOICE% lss 1 goto :invalid_choice
if %ITEM_CHOICE% gtr %ITEM_NUM% goto :invalid_choice

:: Tìm phần mềm tương ứng với số đã chọn
set CURRENT_NUM=0
for %%i in (%MISSING_LIST%) do (
    set /a CURRENT_NUM+=1
    if !CURRENT_NUM! equ %ITEM_CHOICE% (
        echo.
        echo [ACTION] Đang cài đặt %%i...
        call :install_software %%i
        echo.
        echo [CONTINUE] Tiếp tục chọn phần mềm khác...
        goto :selective_menu
    )
)

:invalid_choice
echo.
echo [ERROR] Số không hợp lệ! Vui lòng nhập từ 0 đến %ITEM_NUM%
goto :selective_menu

:: Function cài đặt phần mềm
:install_software
set SOFTWARE=%1

if "%SOFTWARE%"=="DOTNET8" (
    echo [INSTALL] Đang cài đặt .NET 8 SDK...
    winget install Microsoft.DotNet.SDK.8 --accept-package-agreements --accept-source-agreements --silent
    if %errorlevel% neq 0 (
        echo [ERROR] Cài đặt .NET 8 SDK thất bại!
        echo [FALLBACK] Mở trang download thủ công...
        start https://dotnet.microsoft.com/download/dotnet/8.0
    ) else (
        echo [SUCCESS] .NET 8 SDK đã được cài đặt!
        call refreshenv >nul 2>&1
    )
)

if "%SOFTWARE%"=="GIT" (
    echo [INSTALL] Đang cài đặt Git...
    winget install Git.Git --accept-package-agreements --accept-source-agreements --silent
    if %errorlevel% neq 0 (
        echo [ERROR] Cài đặt Git thất bại!
        echo [FALLBACK] Mở trang download thủ công...
        start https://git-scm.com/download/win
    ) else (
        echo [SUCCESS] Git đã được cài đặt!
        call refreshenv >nul 2>&1
    )
)

if "%SOFTWARE%"=="VSCODE" (
    echo [INSTALL] Đang cài đặt Visual Studio Code...
    winget install Microsoft.VisualStudioCode --accept-package-agreements --accept-source-agreements --silent
    if %errorlevel% neq 0 (
        echo [ERROR] Cài đặt VS Code thất bại!
        echo [FALLBACK] Mở trang download thủ công...
        start https://code.visualstudio.com/download
    ) else (
        echo [SUCCESS] Visual Studio Code đã được cài đặt!
        call refreshenv >nul 2>&1
    )
)

if "%SOFTWARE%"=="WINGET" (
    echo [INFO] Winget cần được cài từ Microsoft Store
    echo [OPENING] Đang mở Microsoft Store...
    start ms-windows-store://pdp/?productid=9NBLGGH4NNS1
    echo [MANUAL] Vui lòng cài App Installer từ Store và chạy lại script
)

goto :eof

:recheck_after_install
echo.
echo ===================================================
echo =              KIỂM TRA LẠI                     =
echo ===================================================
echo.
echo [VERIFY] Đang kiểm tra lại tất cả phần mềm...

:: Refresh environment
call refreshenv >nul 2>&1

:: Reset counters
set MISSING_COUNT=0
set MISSING_LIST=
set INSTALLED_COUNT=0
set INSTALLED_LIST=

:: Kiểm tra lại .NET 8 SDK
echo [CHECK] Đang kiểm tra .NET 8 SDK...
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [MISSING] .NET 8 SDK vẫn chưa được cài đặt!
    set /a MISSING_COUNT+=1
    set MISSING_LIST=!MISSING_LIST! DOTNET8
) else (
    for /f "tokens=*" %%a in ('dotnet --version 2^>nul') do (
        set CURRENT_VERSION=%%a
    )

    echo [VERIFY] .NET SDK version sau cài đặt: !CURRENT_VERSION!

    :: Kiểm tra version có phải 8.x.x không
    echo !CURRENT_VERSION! | findstr /r "^8\." >nul
    if %errorlevel% equ 0 (
        echo [OK] .NET 8 SDK: !CURRENT_VERSION!
        set /a INSTALLED_COUNT+=1
        set INSTALLED_LIST=!INSTALLED_LIST! DOTNET8
    ) else (
        echo [MISSING] .NET 8 SDK (hiện tại: !CURRENT_VERSION!)
        set /a MISSING_COUNT+=1
        set MISSING_LIST=!MISSING_LIST! DOTNET8
    )
)

:: Kiểm tra lại Git
echo [CHECK] Đang kiểm tra Git...
git --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [MISSING] Git vẫn chưa được cài đặt!
    set /a MISSING_COUNT+=1
    set MISSING_LIST=!MISSING_LIST! GIT
) else (
    for /f "tokens=*" %%a in ('git --version 2^>nul') do (
        echo [OK] %%a
    )
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! GIT
)

:: Kiểm tra lại VS Code
echo [CHECK] Đang kiểm tra Visual Studio Code...
where code >nul 2>&1
if %errorlevel% neq 0 (
    echo [MISSING] Visual Studio Code vẫn chưa được cài đặt!
    set /a MISSING_COUNT+=1
    set MISSING_LIST=!MISSING_LIST! VSCODE
) else (
    echo [OK] Visual Studio Code đã được cài đặt
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! VSCODE
)

:: Kiểm tra lại Winget
echo [CHECK] Đang kiểm tra Winget...
winget --version >nul 2>&1
if %errorlevel% neq 0 (
    echo [MISSING] Winget vẫn chưa có sẵn!
    set /a MISSING_COUNT+=1
    set MISSING_LIST=!MISSING_LIST! WINGET
) else (
    for /f "tokens=*" %%a in ('winget --version 2^>nul') do (
        echo [OK] Winget: %%a
    )
    set /a INSTALLED_COUNT+=1
    set INSTALLED_LIST=!INSTALLED_LIST! WINGET
)

if %MISSING_COUNT% equ 0 (
    goto :end_success
) else (
    echo.
    echo [INFO] Vẫn còn %MISSING_COUNT% phần mềm chưa được cài đặt
    echo [SUGGESTION] Có thể cần restart Command Prompt hoặc cài thủ công
    goto :end_partial
)



:end_success
echo.
echo ===================================================
echo =              KIỂM TRA THÀNH CÔNG               =
echo ===================================================
echo [SUCCESS] Tất cả phần mềm cần thiết đã được cài đặt!
echo [READY] Môi trường đã sẵn sàng để build AutoTrans
echo [NEXT] Bạn có thể chạy: ..\autoTrans\2-auto-build.bat
echo.
goto :end

:end_partial
echo.
echo ===================================================
echo =              CÀI ĐẶT MỘT PHẦN                 =
echo ===================================================
echo [PARTIAL] Một số phần mềm đã được cài đặt
echo [ACTION] Vui lòng restart Command Prompt và chạy lại script
echo.
goto :end

:end_skip
echo.
echo ===================================================
echo =                  BỎ QUA                        =
echo ===================================================
echo [SKIP] Đã bỏ qua cài đặt phần mềm
echo [INFO] AutoTrans có thể không chạy được nếu thiếu dependencies
echo.
goto :end

:end
echo [INFO] Script hoàn tất. Nhấn phím bất kỳ để đóng...
pause >nul
