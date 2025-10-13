' ========================================
' AUTOTRANS BUILD SCRIPT - DUAL MODE
' ========================================
' TRIPLE-MODE ARCHITECTURE (học từ 9old):
' - Double-click: Console mode với progress chi tiết
' - Shortcut "silent": Delegate sang "silent-internal"
' - "silent-internal": Chạy với cscript hoàn toàn ẩn, KHÔNG có dialog

Dim objShell, objFSO, objExec
Set objShell = CreateObject("WScript.Shell")
Set objFSO = CreateObject("Scripting.FileSystemObject")

' ===== ADVANCED KILL PROCESSES FUNCTION WITH DETAILED LOGGING =====
Sub KillProcessesAdvanced()
    Dim objShell, objExec, output
    Set objShell = CreateObject("WScript.Shell")

    ' Tao log file cho VBS process
    Call LogVBSProcess("=== BAT DAU KILL PROCESSES ===")

    ' Kill tat ca Script Host processes cu (wscript.exe va cscript.exe) truoc
    ' de tranh tich tu nhieu tien trinh build.vbs
    If Not bSilentMode Then WScript.Echo "[~] Don dep Script Host processes cu..."
    Call LogVBSProcess("Bat dau kill Script Host processes...")

    ' Kiểm tra và kill wscript.exe với chi tiết
    Call KillProcessWithLogging("wscript.exe")

    ' CHỈ kill cscript.exe trong silent mode - TRÁNH kill chính nó
    If bSilentMode Then
        Call KillProcessWithLogging("cscript.exe")
    Else
        Call LogVBSProcess("BỎ QUA kill cscript.exe - đang chạy trong console mode")
    End If

    ' Kill các process chính của app
    If Not bSilentMode Then WScript.Echo "[~] Tắt tiến trình app..."
    Call LogVBSProcess("Bắt đầu kill app processes...")

    ' Kill app processes với logging chi tiết
    Call KillProcessWithLogging("autoTrans.exe")
    Call KillProcessWithLogging("dotnet.exe")

    ' Delay cuối để đảm bảo tất cả processes đã thoát hoàn toàn
    WScript.Sleep 2000
    Call LogVBSProcess("Hoàn thành kill processes - delay 2s")

    If Not bSilentMode Then WScript.Echo "[OK] Đã dọn dẹp tất cả tiến trình cũ"
    Call LogVBSProcess("=== KẾT THÚC KILL PROCESSES ===")
End Sub

' Function: Kill process với logging chi tiết
Sub KillProcessWithLogging(processName)
    Dim objShell, objExec, output, countBefore, countAfter
    Set objShell = CreateObject("WScript.Shell")

    ' Đếm số process trước khi kill
    countBefore = CountProcessInstances(processName)
    Call LogVBSProcess("TRƯỚC KILL " & processName & ": " & countBefore & " instances")

    If countBefore = 0 Then
        Call LogVBSProcess(processName & " không chạy - bỏ qua")
        Exit Sub
    End If

    ' Thực hiện kill command
    On Error Resume Next
    Set objExec = objShell.Exec("taskkill /f /im " & processName)
    Do While objExec.Status = 0
        WScript.Sleep 50
    Loop

    ' Lấy output của taskkill
    output = objExec.StdOut.ReadAll()
    Dim exitCode
    exitCode = objExec.ExitCode

    Call LogVBSProcess("TASKKILL " & processName & " - ExitCode: " & exitCode)
    Call LogVBSProcess("TASKKILL OUTPUT: " & Trim(output))

    On Error GoTo 0

    ' Delay ngắn để process thoát
    WScript.Sleep 1000

    ' Đếm lại số process sau khi kill
    countAfter = CountProcessInstances(processName)
    Call LogVBSProcess("SAU KILL " & processName & ": " & countAfter & " instances")

    ' Báo cáo kết quả
    If countAfter < countBefore Then
        Call LogVBSProcess("THÀNH CÔNG: Đã kill " & (countBefore - countAfter) & " instances của " & processName)
    ElseIf countAfter = countBefore Then
        Call LogVBSProcess("THẤT BẠI: Không kill được " & processName & " - vẫn còn " & countAfter & " instances")
    End If
End Sub

' Function: Đếm số instances của process
Function CountProcessInstances(processName)
    Dim objShell, objExec, output, lines, count, i
    Set objShell = CreateObject("WScript.Shell")

    On Error Resume Next
    Set objExec = objShell.Exec("tasklist /fi ""imagename eq " & processName & """ /fo csv")
    Do While objExec.Status = 0
        WScript.Sleep 50
    Loop

    If Err.Number <> 0 Then
        CountProcessInstances = 0
        On Error GoTo 0
        Exit Function
    End If

    output = objExec.StdOut.ReadAll()
    On Error GoTo 0

    ' Đếm số dòng chứa processName (trừ header)
    lines = Split(output, vbCrLf)
    count = 0

    For i = 0 To UBound(lines)
        If InStr(LCase(lines(i)), LCase(processName)) > 0 And _
           InStr(LCase(lines(i)), "image name") = 0 Then
            count = count + 1
        End If
    Next

    CountProcessInstances = count
End Function

' Function: Ghi log VBS process
Sub LogVBSProcess(message)
    Dim objFSO, objFile, timestamp
    Set objFSO = CreateObject("Scripting.FileSystemObject")

    ' Tạo timestamp
    timestamp = Now()

    ' Tạo thư mục logs nếu chưa có
    If Not objFSO.FolderExists("logs") Then
        objFSO.CreateFolder("logs")
    End If

    ' Ghi vào file vbs.log
    On Error Resume Next
    Set objFile = objFSO.OpenTextFile("logs\vbs.log", 8, True) ' 8 = ForAppending
    If Err.Number = 0 Then
        objFile.WriteLine "[" & timestamp & "] " & message
        objFile.Close
    End If
    On Error GoTo 0
End Sub

' Kiểm tra chế độ chạy
Dim bSilentMode
bSilentMode = False

' Kiểm tra có tham số "silent" không
If WScript.Arguments.Count > 0 Then
    If LCase(WScript.Arguments(0)) = "silent" Then
        bSilentMode = True
    End If
End If

' Kích hoạt chế độ deep build nếu có tham số "deep" hoặc "full"
Dim bDeepBuild
bDeepBuild = False
Dim i
For i = 0 To WScript.Arguments.Count - 1
    If LCase(WScript.Arguments(i)) = "deep" Or LCase(WScript.Arguments(i)) = "full" Then
        bDeepBuild = True
    End If
Next

' Thay đổi working directory về thư mục chứa script
objShell.CurrentDirectory = objFSO.GetParentFolderName(WScript.ScriptFullName)

' ========================================
' TRIPLE-MODE ARCHITECTURE
' ========================================

' ========================================
' MODE 1: CONSOLE (Double-click)
' ========================================
If Not bSilentMode Then
    ' Chuyển wscript → cscript để có console
    If InStr(LCase(WScript.FullName), "wscript") > 0 Then
        ' Tạo wrapper batch để set UTF-8 trước khi chạy cscript
        Dim batchPath
        batchPath = objFSO.GetParentFolderName(WScript.ScriptFullName) & "\run_build_utf8.bat"
        
        ' Tạo file batch tạm
        Dim batFile
        Set batFile = objFSO.CreateTextFile(batchPath, True)
        batFile.WriteLine "@echo off"
        batFile.WriteLine "chcp 65001 >nul 2>&1"
        batFile.WriteLine "cscript //nologo """ & WScript.ScriptFullName & """"
        batFile.WriteLine "pause"
        batFile.Close
        
        ' Chạy batch file
        objShell.Run """" & batchPath & """", 1, False
        WScript.Quit
    End If

' ========================================
' MODE 2: SILENT (Shortcut với "silent")
' ========================================
Else
    ' Gọi lại chính nó với cscript và "silent-internal" - HOÀN TOÀN ẨN
    ' Preserve tham số "deep" nếu có
    Dim silentArgs: silentArgs = "silent-internal"
    If bDeepBuild Then silentArgs = silentArgs & " deep"
    objShell.Run "cscript //nologo """ & WScript.ScriptFullName & """ " & silentArgs, 0, True
    WScript.Quit
End If

' Function: Chạy command và kiểm tra kết quả
Function RunCommandWithCheck(command, description, showOutput)
    If Not bSilentMode Then
        WScript.Echo "[~] " & description & "..."
    End If

    Set objExec = objShell.Exec("cmd /c " & command & " 2>&1")
    Do While objExec.Status = 0
        WScript.Sleep 100
    Loop

    Dim output
    output = objExec.StdOut.ReadAll()

    If objExec.ExitCode <> 0 Then
        If Not bSilentMode Then
            WScript.Echo "[ERROR] " & description & " thất bại!"
            If showOutput And output <> "" Then
                WScript.Echo "[*] Output: " & output
            End If
        End If
        RunCommandWithCheck = False
    Else
        If Not bSilentMode Then
            WScript.Echo "[OK] " & description & " thành công"
        End If
        RunCommandWithCheck = True
    End If
End Function

' Function: Kiểm tra file tồn tại
Function FileExists(filePath)
    FileExists = objFSO.FileExists(filePath)
End Function

' Function: Kiểm tra process có đang chạy không
Function IsProcessRunning(processName)
    Set objExec = objShell.Exec("tasklist /fi ""imagename eq " & processName & """ /fo csv")
    Do While objExec.Status = 0
        WScript.Sleep 50
    Loop
    Dim output
    output = objExec.StdOut.ReadAll()
    ' Nếu có process, output sẽ chứa tên process
    IsProcessRunning = (InStr(output, processName) > 0)
End Function

' Main execution
Call LogVBSProcess("=== BẮT ĐẦU BUILD SCRIPT ===")
Call LogVBSProcess("Silent Mode: " & bSilentMode)
Call LogVBSProcess("Deep Build: " & bDeepBuild)
Call LogVBSProcess("Working Directory: " & objShell.CurrentDirectory)

If Not bSilentMode Then
    WScript.Echo "========================================"
    WScript.Echo "AUTOTRANS BUILD SCRIPT"
    WScript.Echo "========================================"
    WScript.Echo ""
End If

' Bước 1: Tắt các tiến trình đang chạy
If Not bSilentMode Then
    WScript.Echo "[~] Tắt tiến trình đang chạy..."
End If

' Kiểm tra trước khi kill
Call LogVBSProcess("=== KIỂM TRA PROCESSES TRƯỚC KHI KILL ===")
If Not bSilentMode Then
    If IsProcessRunning("autoTrans.exe") Then
        WScript.Echo "[*] autoTrans.exe đang chạy - sẽ kill"
        Call LogVBSProcess("autoTrans.exe ĐANG CHẠY - sẽ kill")
    Else
        WScript.Echo "[*] autoTrans.exe không chạy"
        Call LogVBSProcess("autoTrans.exe KHÔNG CHẠY")
    End If

    If IsProcessRunning("dotnet.exe") Then
        WScript.Echo "[*] dotnet.exe đang chạy - sẽ kill"
        Call LogVBSProcess("dotnet.exe ĐANG CHẠY - sẽ kill")
    Else
        WScript.Echo "[*] dotnet.exe không chạy"
        Call LogVBSProcess("dotnet.exe KHÔNG CHẠY")
    End If
End If

' Kill processes - SỬ DỤNG FUNCTION NÂNG CAP
Call LogVBSProcess("=== BẮT ĐẦU KILL PROCESSES ===")
Call KillProcessesAdvanced()

' Delay bổ sung để đảm bảo processes đã thoát hoàn toàn trước khi xóa files
Call LogVBSProcess("Delay bổ sung 3s trước khi xóa files...")
WScript.Sleep 3000

' Kiểm tra lại sau khi kill
Call LogVBSProcess("=== KIỂM TRA LẠI SAU KHI KILL ===")
If Not bSilentMode Then
    WScript.Echo "[*] Kiểm tra lại sau khi kill..."
    If IsProcessRunning("autoTrans.exe") Then
        WScript.Echo "[WARNING] autoTrans.exe vẫn còn chạy!"
        Call LogVBSProcess("WARNING: autoTrans.exe VẪN CÒN CHẠY!")
    Else
        WScript.Echo "[OK] autoTrans.exe đã tắt hoàn toàn"
        Call LogVBSProcess("OK: autoTrans.exe đã tắt hoàn toàn")
    End If

    If IsProcessRunning("dotnet.exe") Then
        WScript.Echo "[WARNING] dotnet.exe vẫn còn chạy!"
        Call LogVBSProcess("WARNING: dotnet.exe VẪN CÒN CHẠY!")
    Else
        WScript.Echo "[OK] dotnet.exe đã tắt hoàn toàn"
        Call LogVBSProcess("OK: dotnet.exe đã tắt hoàn toàn")
    End If
End If

' Bước 2: Dọn dẹp files cũ
If Not bSilentMode Then
    WScript.Echo "[~] Dọn dẹp files cũ..."
End If

' Tạo thư mục logs nếu chưa có
If Not objFSO.FolderExists("logs") Then
    objFSO.CreateFolder("logs")
End If

' Xóa log files cũ
On Error Resume Next
If objFSO.FileExists("logs\build.log") Then
    objFSO.DeleteFile("logs\build.log")
    If Err.Number <> 0 And Not bSilentMode Then
        WScript.Echo "[WARNING] Không thể xóa build.log (đang được sử dụng)"
        Err.Clear
    End If
End If

If objFSO.FileExists("logs\test.log") Then
    objFSO.DeleteFile("logs\test.log")
    If Err.Number <> 0 And Not bSilentMode Then
        WScript.Echo "[WARNING] Không thể xóa test.log (app chưa thoát hoàn toàn)"
        Err.Clear
    End If
End If
On Error GoTo 0

' Xóa các file tạm WPF
Dim folder, file
Set folder = objFSO.GetFolder(".")
For Each file In folder.Files
    If InStr(file.Name, "autoTrans_") > 0 And InStr(file.Name, "_wpftmp.csproj") > 0 Then
        objFSO.DeleteFile(file.Path)
    End If
Next

If Not bSilentMode Then
    WScript.Echo "[OK] Dọn dẹp hoàn thành"
End If

' Bước 3: Clean build cũ
If Not RunCommandWithCheck("dotnet clean autoTrans.csproj --verbosity quiet", "Clean build cũ", False) Then
    If Not bSilentMode Then
        WScript.Echo ""
        WScript.Echo "Nhấn Enter để thoát..."
        WScript.StdIn.ReadLine
    End If
    WScript.Quit 1
End If

' Bước 4: Clear NuGet cache (chỉ khi deep)
If bDeepBuild Then
    If Not RunCommandWithCheck("dotnet nuget locals all --clear", "Clear NuGet cache", False) Then
        If Not bSilentMode Then
            WScript.Echo ""
            WScript.Echo "Nhấn Enter để thoát..."
            WScript.StdIn.ReadLine
        End If
        WScript.Quit 1
    End If
Else
    If Not bSilentMode Then
        WScript.Echo "[*] Bỏ qua Clear NuGet cache (fast mode)"
    End If
End If

' Bước 5: Restore NuGet packages
If Not RunCommandWithCheck("dotnet restore autoTrans.csproj --verbosity minimal", "Khôi phục gói NuGet", True) Then
    If Not bSilentMode Then
        WScript.Echo "[*] Kiểm tra kết nối mạng và thử lại"
        WScript.Echo ""
        WScript.Echo "Nhấn Enter để thoát..."
        WScript.StdIn.ReadLine
    End If
    WScript.Quit 1
End If

' Bước 6: Kiểm tra packages quan trọng
Dim userProfile
userProfile = objShell.ExpandEnvironmentStrings("%USERPROFILE%")

If Not objFSO.FolderExists(userProfile & "\.nuget\packages\handycontrol") Then
    If Not RunCommandWithCheck("dotnet restore autoTrans.csproj --force --verbosity minimal", "Retry khôi phục HandyControl", True) Then
        If Not bSilentMode Then
            WScript.Echo "[ERROR] Khôi phục HandyControl thất bại!"
            WScript.Echo ""
            WScript.Echo "Nhấn Enter để thoát..."
            WScript.StdIn.ReadLine
        End If
        WScript.Quit 1
    End If
End If

If Not objFSO.FolderExists(userProfile & "\.nuget\packages\communitytoolkit.mvvm") Then
    If Not RunCommandWithCheck("dotnet restore autoTrans.csproj --force --verbosity minimal", "Retry khôi phục CommunityToolkit.Mvvm", True) Then
        If Not bSilentMode Then
            WScript.Echo "[ERROR] Khôi phục CommunityToolkit.Mvvm thất bại!"
            WScript.Echo ""
            WScript.Echo "Nhấn Enter để thoát..."
            WScript.StdIn.ReadLine
        End If
        WScript.Quit 1
    End If
End If

' Bước 7: Build RELEASE
Call LogVBSProcess("=== BẮT ĐẦU BUILD RELEASE ===")
If Not bSilentMode Then
    WScript.Echo ""
    WScript.Echo "PHIÊN BẢN RELEASE - CHẾ ĐỘ SẢN XUẤT"
    WScript.Echo "[~] Đang build RELEASE..."
End If

' Build với logging
Dim buildCommand
buildCommand = "cmd /c dotnet build autoTrans.csproj --configuration Release --verbosity quiet --no-restore -nologo > logs\build.log 2>&1"
Call LogVBSProcess("Build command: " & buildCommand)
Set objExec = objShell.Exec(buildCommand)

' Hiển thị progress trong khi build
Dim buildTimeout
buildTimeout = 0
Do While objExec.Status = 0
    WScript.Sleep 1000
    buildTimeout = buildTimeout + 1000

    If Not bSilentMode And buildTimeout Mod 5000 = 0 Then
        WScript.Echo "[*] Đang build... (" & (buildTimeout / 1000) & "s)"
        Call LogVBSProcess("Build progress: " & (buildTimeout / 1000) & "s")
    End If

    ' Timeout sau 120 giây
    If buildTimeout > 120000 Then
        If Not bSilentMode Then
            WScript.Echo "[ERROR] Build timeout - quá 120 giây"
        End If
        Call LogVBSProcess("ERROR: Build timeout - quá 120 giây")
        WScript.Quit 1
    End If
Loop

' Kiểm tra kết quả build
Call LogVBSProcess("Build completed - ExitCode: " & objExec.ExitCode)
If objExec.ExitCode <> 0 Then
    If Not bSilentMode Then
        WScript.Echo "[ERROR] BUILD THẤT BẠI"
        WScript.Echo "[*] Kiểm tra lỗi compile trong logs/build.log"
        WScript.Echo "[*] Hoặc chạy: dotnet build autoTrans.csproj --verbosity normal"
        WScript.Echo ""
        WScript.Echo "Nhấn Enter để thoát..."
        WScript.StdIn.ReadLine
    End If
    Call LogVBSProcess("ERROR: BUILD THẤT BẠI - ExitCode: " & objExec.ExitCode)
    WScript.Quit 1
End If
Call LogVBSProcess("BUILD THÀNH CÔNG")

' Bước 8: Kiểm tra file executable
Dim exePath
exePath = "bin\Release\net8.0-windows\win-x64\autoTrans.dll"

If Not FileExists(exePath) Then
    If Not bSilentMode Then
        WScript.Echo "[ERROR] Không tìm thấy file autoTrans.dll!"
        WScript.Echo "[*] Đường dẫn: " & objShell.CurrentDirectory & "\" & exePath
        WScript.Echo "[*] Thử build lại: dotnet build autoTrans.csproj --configuration Release"
        WScript.Echo ""
        WScript.Echo "Nhấn Enter để thoát..."
        WScript.StdIn.ReadLine
    End If
    WScript.Quit 1
End If

' Bước 9: Thành công và chạy app
Call LogVBSProcess("=== THÀNH CÔNG BUILD - BẮT ĐẦU CHẠY APP ===")
Call LogVBSProcess("Executable path: " & objShell.CurrentDirectory & "\" & exePath)

If Not bSilentMode Then
    WScript.Echo ""
    WScript.Echo "========================================"
    WScript.Echo "[OK] RELEASE BUILD THÀNH CÔNG!"
    WScript.Echo "========================================"
    WScript.Echo "[*] Đường dẫn: " & objShell.CurrentDirectory & "\" & exePath
    WScript.Echo "[*] Chế độ sản xuất - Minimal logging"
    WScript.Echo "[*] Ứng dụng dịch thuật tự động"
    WScript.Echo ""
    WScript.Echo "Khởi chạy autoTrans Release..."
    WScript.Echo "[*] App chạy nền trong system tray"
    WScript.Echo "[*] Click icon khay hệ thống để mở settings"
    WScript.Echo ""
End If

' Chạy app với dotnet
Dim runExePath
runExePath = "bin\Release\net8.0-windows\win-x64\autoTrans.dll"
Call LogVBSProcess("Chạy app command: dotnet """ & runExePath & """")
objShell.Run "dotnet """ & runExePath & """", 0, False
Call LogVBSProcess("App đã được khởi chạy")

' Kiểm tra app có chạy không sau 2 giây
WScript.Sleep 2000
If IsProcessRunning("dotnet.exe") Then
    Call LogVBSProcess("XÁC NHẬN: autoTrans đã chạy thành công")
Else
    Call LogVBSProcess("CẢNH BÁO: autoTrans không chạy sau khi khởi động")
End If

If Not bSilentMode Then
    WScript.Echo "[OK] Console sẽ giữ mở đến khi bạn nhấn Enter."
    WScript.Echo "Sử dụng system tray để truy cập app"
    WScript.Echo ""
    WScript.Echo "Nhấn Enter để thoát..."
    On Error Resume Next
    WScript.StdIn.ReadLine
    On Error GoTo 0
End If

Call LogVBSProcess("=== KẾT THÚC BUILD SCRIPT ===")

' Cleanup: Xóa batch file tạm nếu có
On Error Resume Next
Dim tempBatchPath
tempBatchPath = objFSO.GetParentFolderName(WScript.ScriptFullName) & "\run_build_utf8.bat"
If objFSO.FileExists(tempBatchPath) Then
    objFSO.DeleteFile(tempBatchPath)
    Call LogVBSProcess("Đã xóa file batch tạm: " & tempBatchPath)
End If
On Error GoTo 0

WScript.Quit 0

' ========================================
' MODE 3: SILENT-INTERNAL (Chạy với cscript hoàn toàn ẩn)
' ========================================
If WScript.Arguments.Count > 0 Then
    If LCase(WScript.Arguments(0)) = "silent-internal" Then
        ' Bây giờ chạy với cscript - thực hiện build hoàn toàn ẩn
        On Error Resume Next

        ' Check deep build mode từ arguments
        Dim bDeepBuildInternal: bDeepBuildInternal = False
        Dim j
        For j = 0 To WScript.Arguments.Count - 1
            If LCase(WScript.Arguments(j)) = "deep" Or LCase(WScript.Arguments(j)) = "full" Then
                bDeepBuildInternal = True
            End If
        Next

        ' Set working directory
        objShell.CurrentDirectory = objFSO.GetParentFolderName(WScript.ScriptFullName)
        Call LogVBSProcess("=== BẮT ĐẦU SILENT-INTERNAL MODE ===")
        Call LogVBSProcess("Working Directory: " & objShell.CurrentDirectory)

        ' Tắt tiến trình đang chạy - SỬ DỤNG FUNCTION NÂNG CAP
        Call LogVBSProcess("Bắt đầu kill processes trong silent mode...")
        Call KillProcessesAdvanced()

        ' Dọn dẹp files cũ
        If Not objFSO.FolderExists("logs") Then objFSO.CreateFolder("logs")
        If objFSO.FileExists("logs\build.log") Then objFSO.DeleteFile("logs\build.log")
        If objFSO.FileExists("logs\test.log") Then objFSO.DeleteFile("logs\test.log")

        ' Clean build
        Set objExec = objShell.Exec("cmd /c dotnet clean autoTrans.csproj --verbosity quiet >nul 2>&1")
        Do While objExec.Status = 0: WScript.Sleep 100: Loop
        If objExec.ExitCode <> 0 Then WScript.Quit 1

        ' Clear NuGet cache (chỉ khi deep)
        If bDeepBuildInternal Then
            Set objExec = objShell.Exec("cmd /c dotnet nuget locals all --clear >nul 2>&1")
            Do While objExec.Status = 0: WScript.Sleep 100: Loop
            If objExec.ExitCode <> 0 Then WScript.Quit 1
        End If

        ' Restore packages
        Set objExec = objShell.Exec("cmd /c dotnet restore autoTrans.csproj --verbosity minimal >nul 2>&1")
        Do While objExec.Status = 0: WScript.Sleep 100: Loop
        If objExec.ExitCode <> 0 Then WScript.Quit 1

        ' Build RELEASE
        Set objExec = objShell.Exec("cmd /c dotnet build autoTrans.csproj --configuration Release --verbosity quiet --no-restore -nologo > logs\build.log 2>&1")
        Dim silentBuildTimeout: silentBuildTimeout = 0
        Do While objExec.Status = 0
            WScript.Sleep 1000
            silentBuildTimeout = silentBuildTimeout + 1000
            If silentBuildTimeout > 120000 Then WScript.Quit 1  ' Timeout
        Loop
        If objExec.ExitCode <> 0 Then WScript.Quit 1

        ' Kiểm tra executable
        Dim silentExePath: silentExePath = "bin\Release\net8.0-windows\win-x64\autoTrans.dll"
        Call LogVBSProcess("Kiểm tra executable: " & silentExePath)
        If Not objFSO.FileExists(silentExePath) Then
            Call LogVBSProcess("ERROR: Không tìm thấy executable - " & silentExePath)
            WScript.Quit 1
        End If
        Call LogVBSProcess("Executable tồn tại - OK")

        ' Chạy app HOÀN TOÀN ẨN
        Call LogVBSProcess("Chạy app silent mode: " & silentExePath)
        objShell.Run "dotnet """ & silentExePath & """", 0, False

        ' Kiểm tra app có chạy không sau 2 giây
        WScript.Sleep 2000
        If IsProcessRunning("dotnet.exe") Then
            Call LogVBSProcess("XÁC NHẬN: autoTrans đã chạy thành công trong silent mode")
        Else
            Call LogVBSProcess("CẢNH BÁO: autoTrans không chạy sau khi khởi động silent mode")
        End If

        ' Thoát im lặng
        Call LogVBSProcess("=== KẾT THÚC SILENT-INTERNAL MODE ===")
        On Error GoTo 0
        WScript.Quit 0
    End If
End If
