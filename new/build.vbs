' ========================================
' AUTOTRANS BUILD SCRIPT - DUAL MODE
' ========================================
' TRIPLE-MODE ARCHITECTURE (hoc tu git-reset-cache.vbs):
' - Double-click: Console mode voi progress chi tiet
' - Shortcut "silent": Delegate sang "silent-internal"
' - "silent-internal": Chay voi cscript hoan toan an, KHONG co dialog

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

    ' Kiem tra va kill wscript.exe voi chi tiet
    Call KillProcessWithLogging("wscript.exe")

    ' CHI kill cscript.exe trong silent mode - TRANH kill chinh no
    If bSilentMode Then
        Call KillProcessWithLogging("cscript.exe")
    Else
        Call LogVBSProcess("BO QUA kill cscript.exe - dang chay trong console mode")
    End If

    ' Kill cac process chinh cua app
    If Not bSilentMode Then WScript.Echo "[~] Tat tien trinh app..."
    Call LogVBSProcess("Bat dau kill app processes...")

    ' Kill app processes voi logging chi tiet
    Call KillProcessWithLogging("autoTrans.exe")
    Call KillProcessWithLogging("dotnet.exe")

    ' Delay cuoi de dam bao tat ca processes da thoat hoan toan
    WScript.Sleep 2000
    Call LogVBSProcess("Hoan thanh kill processes - delay 2s")

    If Not bSilentMode Then WScript.Echo "[OK] Da don dep tat ca tien trinh cu"
    Call LogVBSProcess("=== KET THUC KILL PROCESSES ===")
End Sub

' Function: Kill process voi logging chi tiet
Sub KillProcessWithLogging(processName)
    Dim objShell, objExec, output, countBefore, countAfter
    Set objShell = CreateObject("WScript.Shell")

    ' Dem so process truoc khi kill
    countBefore = CountProcessInstances(processName)
    Call LogVBSProcess("TRUOC KILL " & processName & ": " & countBefore & " instances")

    If countBefore = 0 Then
        Call LogVBSProcess(processName & " khong chay - bo qua")
        Exit Sub
    End If

    ' Thuc hien kill command
    On Error Resume Next
    Set objExec = objShell.Exec("taskkill /f /im " & processName)
    Do While objExec.Status = 0
        WScript.Sleep 50
    Loop

    ' Lay output cua taskkill
    output = objExec.StdOut.ReadAll()
    Dim exitCode
    exitCode = objExec.ExitCode

    Call LogVBSProcess("TASKKILL " & processName & " - ExitCode: " & exitCode)
    Call LogVBSProcess("TASKKILL OUTPUT: " & Trim(output))

    On Error GoTo 0

    ' Delay ngan de process thoat
    WScript.Sleep 1000

    ' Dem lai so process sau khi kill
    countAfter = CountProcessInstances(processName)
    Call LogVBSProcess("SAU KILL " & processName & ": " & countAfter & " instances")

    ' Bao cao ket qua
    If countAfter < countBefore Then
        Call LogVBSProcess("THANH CONG: Da kill " & (countBefore - countAfter) & " instances cua " & processName)
    ElseIf countAfter = countBefore Then
        Call LogVBSProcess("THAT BAI: Khong kill duoc " & processName & " - van con " & countAfter & " instances")
    End If
End Sub

' Function: Dem so instances cua process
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

    ' Dem so dong chua processName (tru header)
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

    ' Tao timestamp
    timestamp = Now()

    ' Tao thu muc logs neu chua co
    If Not objFSO.FolderExists("logs") Then
        objFSO.CreateFolder("logs")
    End If

    ' Ghi vao file vbs.log
    On Error Resume Next
    Set objFile = objFSO.OpenTextFile("logs\vbs.log", 8, True) ' 8 = ForAppending
    If Err.Number = 0 Then
        objFile.WriteLine "[" & timestamp & "] " & message
        objFile.Close
    End If
    On Error GoTo 0
End Sub

' Kiem tra che do chay
Dim bSilentMode
bSilentMode = False

' Kiem tra co tham so "silent" khong
If WScript.Arguments.Count > 0 Then
    If LCase(WScript.Arguments(0)) = "silent" Then
        bSilentMode = True
    End If
End If
' Kich hoat che do deep build neu co tham so "deep" hoac "full"
Dim bDeepBuild
bDeepBuild = False
Dim i
For i = 0 To WScript.Arguments.Count - 1
    If LCase(WScript.Arguments(i)) = "deep" Or LCase(WScript.Arguments(i)) = "full" Then
        bDeepBuild = True
    End If
Next


' Thay doi working directory ve thu muc chua script
objShell.CurrentDirectory = objFSO.GetParentFolderName(WScript.ScriptFullName)

' ========================================
' TRIPLE-MODE ARCHITECTURE (hoc tu git-reset-cache.vbs)
' ========================================

' ========================================
' MODE 1: CONSOLE (Double-click)
' ========================================
If Not bSilentMode Then
    ' Chuyen wscript → cscript de co console
    If InStr(LCase(WScript.FullName), "wscript") > 0 Then
        objShell.Run "cscript //nologo """ & WScript.ScriptFullName & """", 1, False
        WScript.Quit
    End If

    ' Thiet lap UTF-8 cho console
    objShell.Run "chcp 65001 >nul", 0, True

' ========================================
' MODE 2: SILENT (Shortcut voi "silent")
' ========================================
Else
    ' Goi lai chinh no voi cscript va "silent-internal" - HOAN TOAN AN
    ' Preserve tham so "deep" neu co
    Dim silentArgs: silentArgs = "silent-internal"
    If bDeepBuild Then silentArgs = silentArgs & " deep"
    objShell.Run "cscript //nologo """ & WScript.ScriptFullName & """ " & silentArgs, 0, True
    WScript.Quit
End If

' Function: Chay command va kiem tra ket qua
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
            WScript.Echo "[ERROR] " & description & " that bai!"
            If showOutput And output <> "" Then
                WScript.Echo "[*] Output: " & output
            End If
        End If
        RunCommandWithCheck = False
    Else
        If Not bSilentMode Then
            WScript.Echo "[OK] " & description & " thanh cong"
        End If
        RunCommandWithCheck = True
    End If
End Function

' Function: Kiem tra file ton tai
Function FileExists(filePath)
    FileExists = objFSO.FileExists(filePath)
End Function



' Main execution
Call LogVBSProcess("=== BAT DAU BUILD SCRIPT ===")
Call LogVBSProcess("Silent Mode: " & bSilentMode)
Call LogVBSProcess("Deep Build: " & bDeepBuild)
Call LogVBSProcess("Working Directory: " & objShell.CurrentDirectory)

If Not bSilentMode Then
    WScript.Echo "========================================"
    WScript.Echo "AUTOTRANS BUILD SCRIPT - FAST MODE"
    WScript.Echo "========================================"
    WScript.Echo ""
End If

' Buoc 1: Tat cac tien trinh dang chay
If Not bSilentMode Then
    WScript.Echo "[~] Tat tien trinh dang chay..."
End If

' Function: Kiem tra process co dang chay khong
Function IsProcessRunning(processName)
    Set objExec = objShell.Exec("tasklist /fi ""imagename eq " & processName & """ /fo csv")
    Do While objExec.Status = 0
        WScript.Sleep 50
    Loop
    Dim output
    output = objExec.StdOut.ReadAll()
    ' Neu co process, output se chua ten process
    IsProcessRunning = (InStr(output, processName) > 0)
End Function

' Kiem tra truoc khi kill
Call LogVBSProcess("=== KIEM TRA PROCESSES TRUOC KHI KILL ===")
If Not bSilentMode Then
    If IsProcessRunning("autoTrans.exe") Then
        WScript.Echo "[*] autoTrans.exe dang chay - se kill"
        Call LogVBSProcess("autoTrans.exe DANG CHAY - se kill")
    Else
        WScript.Echo "[*] autoTrans.exe khong chay"
        Call LogVBSProcess("autoTrans.exe KHONG CHAY")
    End If

    If IsProcessRunning("dotnet.exe") Then
        WScript.Echo "[*] dotnet.exe dang chay - se kill"
        Call LogVBSProcess("dotnet.exe DANG CHAY - se kill")
    Else
        WScript.Echo "[*] dotnet.exe khong chay"
        Call LogVBSProcess("dotnet.exe KHONG CHAY")
    End If
End If

' Kill processes - SU DUNG FUNCTION NANG CAP
Call LogVBSProcess("=== BAT DAU KILL PROCESSES ===")
Call KillProcessesAdvanced()

' Delay bo sung de dam bao processes da thoat hoan toan truoc khi xoa files
Call LogVBSProcess("Delay bo sung 3s truoc khi xoa files...")
WScript.Sleep 3000

' Kiem tra lai sau khi kill
Call LogVBSProcess("=== KIEM TRA LAI SAU KHI KILL ===")
If Not bSilentMode Then
    WScript.Echo "[*] Kiem tra lai sau khi kill..."
    If IsProcessRunning("autoTrans.exe") Then
        WScript.Echo "[WARNING] autoTrans.exe van con chay!"
        Call LogVBSProcess("WARNING: autoTrans.exe VAN CON CHAY!")
    Else
        WScript.Echo "[OK] autoTrans.exe da tat hoan toan"
        Call LogVBSProcess("OK: autoTrans.exe da tat hoan toan")
    End If

    If IsProcessRunning("dotnet.exe") Then
        WScript.Echo "[WARNING] dotnet.exe van con chay!"
        Call LogVBSProcess("WARNING: dotnet.exe VAN CON CHAY!")
    Else
        WScript.Echo "[OK] dotnet.exe da tat hoan toan"
        Call LogVBSProcess("OK: dotnet.exe da tat hoan toan")
    End If
End If

' Buoc 2: Don dep files cu
If Not bSilentMode Then
    WScript.Echo "[~] Don dep files cu..."
End If

' Tao thu muc logs neu chua co
If Not objFSO.FolderExists("logs") Then
    objFSO.CreateFolder("logs")
End If

' Xoa log files cu
If Not bSilentMode Then
    WScript.Echo "[~] Don dep files cu..."
End If

On Error Resume Next
If objFSO.FileExists("logs\build.log") Then
    objFSO.DeleteFile("logs\build.log")
    If Err.Number <> 0 And Not bSilentMode Then
        WScript.Echo "[WARNING] Khong the xoa build.log (dang duoc su dung)"
        Err.Clear
    End If
End If

If objFSO.FileExists("logs\test.log") Then
    objFSO.DeleteFile("logs\test.log")
    If Err.Number <> 0 And Not bSilentMode Then
        WScript.Echo "[WARNING] Khong the xoa test.log (app chua thoat hoan toan)"
        Err.Clear
    End If
End If
On Error GoTo 0

' Xoa cac file tam WPF
Dim folder, file
Set folder = objFSO.GetFolder(".")
For Each file In folder.Files
    If InStr(file.Name, "autoTrans_") > 0 And InStr(file.Name, "_wpftmp.csproj") > 0 Then
        objFSO.DeleteFile(file.Path)
    End If
Next

If Not bSilentMode Then
    WScript.Echo "[OK] Don dep hoan thanh"
End If

' Buoc 3: Clean build cu
If Not RunCommandWithCheck("dotnet clean autoTrans.csproj --verbosity quiet", "Clean build cu", False) Then
    If Not bSilentMode Then
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
    End If
    WScript.Quit 1
End If

' Buoc 4: Clear NuGet cache (chi khi deep)
If bDeepBuild Then
    If Not RunCommandWithCheck("dotnet nuget locals all --clear", "Clear NuGet cache", False) Then
        If Not bSilentMode Then
            WScript.Echo ""
            WScript.Echo "Nhan Enter de thoat..."
            WScript.StdIn.ReadLine
        End If
        WScript.Quit 1
    End If
Else
    If Not bSilentMode Then
        WScript.Echo "[*] Bo qua Clear NuGet cache (fast mode)"
    End If
End If

' Buoc 5: Restore NuGet packages
If Not RunCommandWithCheck("dotnet restore autoTrans.csproj --verbosity minimal", "Khoi phuc goi NuGet", True) Then
    If Not bSilentMode Then
        WScript.Echo "[*] Kiem tra ket noi mang va thu lai"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
    End If
    WScript.Quit 1
End If

' Buoc 6: Kiem tra packages quan trong
Dim userProfile
userProfile = objShell.ExpandEnvironmentStrings("%USERPROFILE%")

If Not objFSO.FolderExists(userProfile & "\.nuget\packages\handycontrol") Then
    If Not RunCommandWithCheck("dotnet restore autoTrans.csproj --force --verbosity minimal", "Retry khoi phuc HandyControl", True) Then
        If Not bSilentMode Then
            WScript.Echo "[ERROR] Khoi phuc HandyControl that bai!"
            WScript.Echo ""
            WScript.Echo "Nhan Enter de thoat..."
            WScript.StdIn.ReadLine
        End If
        WScript.Quit 1
    End If
End If

If Not objFSO.FolderExists(userProfile & "\.nuget\packages\communitytoolkit.mvvm") Then
    If Not RunCommandWithCheck("dotnet restore autoTrans.csproj --force --verbosity minimal", "Retry khoi phuc CommunityToolkit.Mvvm", True) Then
        If Not bSilentMode Then
            WScript.Echo "[ERROR] Khoi phuc CommunityToolkit.Mvvm that bai!"
            WScript.Echo ""
            WScript.Echo "Nhan Enter de thoat..."
            WScript.StdIn.ReadLine
        End If
        WScript.Quit 1
    End If
End If

' Buoc 7: Build DEBUG
Call LogVBSProcess("=== BAT DAU BUILD DEBUG ===")
If Not bSilentMode Then
    WScript.Echo ""
    WScript.Echo "PHIEN BAN DEBUG - CHE DO PHAT TRIEN"
    WScript.Echo "[~] Dang build DEBUG..."
End If

' Bo qua clean lap lai (fast mode) - da clean o Buoc 3

' Build voi logging
Dim buildCommand
buildCommand = "cmd /c dotnet build autoTrans.csproj --configuration Debug --verbosity quiet --no-restore -nologo > logs\build.log 2>&1"
Call LogVBSProcess("Build command: " & buildCommand)
Set objExec = objShell.Exec(buildCommand)

' Hien thi progress trong khi build
Dim buildTimeout
buildTimeout = 0
Do While objExec.Status = 0
    WScript.Sleep 1000
    buildTimeout = buildTimeout + 1000

    If Not bSilentMode And buildTimeout Mod 5000 = 0 Then
        WScript.Echo "[*] Dang build... (" & (buildTimeout / 1000) & "s)"
        Call LogVBSProcess("Build progress: " & (buildTimeout / 1000) & "s")
    End If

    ' Timeout sau 120 giay
    If buildTimeout > 120000 Then
        If Not bSilentMode Then
            WScript.Echo "[ERROR] Build timeout - qua 120 giay"
        End If
        Call LogVBSProcess("ERROR: Build timeout - qua 120 giay")
        WScript.Quit 1
    End If
Loop

' Kiem tra ket qua build
Call LogVBSProcess("Build completed - ExitCode: " & objExec.ExitCode)
If objExec.ExitCode <> 0 Then
    If Not bSilentMode Then
        WScript.Echo "[ERROR] BUILD THAT BAI"
        WScript.Echo "[*] Kiem tra loi compile trong logs/build.log"
        WScript.Echo "[*] Hoac chay: dotnet build autoTrans.csproj --verbosity normal"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
    End If
    Call LogVBSProcess("ERROR: BUILD THAT BAI - ExitCode: " & objExec.ExitCode)
    WScript.Quit 1
End If
Call LogVBSProcess("BUILD THANH CONG")

' Buoc 3: Kiem tra file executable
Dim exePath
exePath = "bin\Debug\net8.0-windows\win-x64\autoTrans.exe"

If Not FileExists(exePath) Then
    If Not bSilentMode Then
        WScript.Echo "[ERROR] Khong tim thay file autoTrans.exe!"
        WScript.Echo "[*] Duong dan: " & objShell.CurrentDirectory & "\" & exePath
        WScript.Echo "[*] Thu build lai: dotnet build autoTrans.csproj --configuration Debug"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
    End If
    WScript.Quit 1
End If

' Buoc 9: Thanh cong va chay app
Call LogVBSProcess("=== THANH CONG BUILD - BAT DAU CHAY APP ===")
Call LogVBSProcess("Executable path: " & objShell.CurrentDirectory & "\" & exePath)

If Not bSilentMode Then
    WScript.Echo ""
    WScript.Echo "========================================"
    WScript.Echo "[OK] DEBUG BUILD THANH CONG!"
    WScript.Echo "========================================"
    WScript.Echo "[*] Duong dan: " & objShell.CurrentDirectory & "\" & exePath
    WScript.Echo "[*] Che do phat trien - Full logging voi Serilog"
    WScript.Echo "[*] ~20MB (multi-file voi dependencies)"
    WScript.Echo "[*] Ho tro: FFmpeg, HandyControl UI, AI Scene Naming"
    WScript.Echo "[*] Can FFmpeg de xu ly video"
    WScript.Echo "[*] Ho tro Ollama va OpenRouter cho AI naming"
    WScript.Echo ""
    WScript.Echo "Khoi chay autoTrans Debug..."
    WScript.Echo "[*] App chay nen, console tu dong"
    WScript.Echo "[*] Debug mode - Xem logs/test.log de biet chi tiet"
    WScript.Echo "[*] Video Scene Cutter voi AI-powered naming"
    WScript.Echo ""
End If

' Chay app
Call LogVBSProcess("Chay app command: " & """" & exePath & """")
objShell.Run """" & exePath & """", 1, False
Call LogVBSProcess("App da duoc khoi chay")

' Kiem tra app co chay khong sau 2 giay
WScript.Sleep 2000
If IsProcessRunning("autoTrans.exe") Then
    Call LogVBSProcess("XAC NHAN: autoTrans.exe da chay thanh cong")

    ' FORCE app len foreground bang AppActivate
    On Error Resume Next
    objShell.AppActivate "autoTrans"
    If Err.Number = 0 Then
        Call LogVBSProcess("Da dua app len foreground")
    Else
        Call LogVBSProcess("Khong the dua app len foreground - app co the bi an")
    End If
    On Error GoTo 0
Else
    Call LogVBSProcess("CANH BAO: autoTrans.exe khong chay sau khi khoi dong")
End If

If Not bSilentMode Then
    WScript.Echo "[OK] Console se giu mo den khi ban nhan Enter."
    WScript.Echo "Su dung giao dien de cat video thanh cac scene"
    WScript.Echo ""
    WScript.Echo "Nhan Enter de thoat..."
    On Error Resume Next
    WScript.StdIn.ReadLine
    On Error GoTo 0
End If

Call LogVBSProcess("=== KET THUC BUILD SCRIPT ===")
WScript.Quit 0

' ========================================
' MODE 3: SILENT-INTERNAL (Chay voi cscript hoan toan an)
' ========================================
If WScript.Arguments.Count > 0 Then
    If LCase(WScript.Arguments(0)) = "silent-internal" Then
        ' Bay gio chay voi cscript - thuc hien build hoan toan an
        On Error Resume Next

        ' Check deep build mode tu arguments
        Dim bDeepBuildInternal: bDeepBuildInternal = False
        Dim j
        For j = 0 To WScript.Arguments.Count - 1
            If LCase(WScript.Arguments(j)) = "deep" Or LCase(WScript.Arguments(j)) = "full" Then
                bDeepBuildInternal = True
            End If
        Next

        ' Set working directory
        objShell.CurrentDirectory = objFSO.GetParentFolderName(WScript.ScriptFullName)
        Call LogVBSProcess("=== BAT DAU SILENT-INTERNAL MODE ===")
        Call LogVBSProcess("Working Directory: " & objShell.CurrentDirectory)

        ' Tat tien trinh dang chay - SU DUNG FUNCTION NANG CAP
        Call LogVBSProcess("Bat dau kill processes trong silent mode...")
        Call KillProcessesAdvanced()



        ' Don dep files cu
        If Not objFSO.FolderExists("logs") Then objFSO.CreateFolder("logs")
        If objFSO.FileExists("logs\build.log") Then objFSO.DeleteFile("logs\build.log")
        If objFSO.FileExists("logs\test.log") Then objFSO.DeleteFile("logs\test.log")

        ' Clean build
        Set objExec = objShell.Exec("cmd /c dotnet clean autoTrans.csproj --verbosity quiet >nul 2>&1")
        Do While objExec.Status = 0: WScript.Sleep 100: Loop
        If objExec.ExitCode <> 0 Then WScript.Quit 1

        ' Clear NuGet cache (chi khi deep)
        If bDeepBuildInternal Then
            Set objExec = objShell.Exec("cmd /c dotnet nuget locals all --clear >nul 2>&1")
            Do While objExec.Status = 0: WScript.Sleep 100: Loop
            If objExec.ExitCode <> 0 Then WScript.Quit 1
        End If

        ' Restore packages
        Set objExec = objShell.Exec("cmd /c dotnet restore autoTrans.csproj --verbosity minimal >nul 2>&1")
        Do While objExec.Status = 0: WScript.Sleep 100: Loop
        If objExec.ExitCode <> 0 Then WScript.Quit 1

        ' Build DEBUG
        Set objExec = objShell.Exec("cmd /c dotnet build autoTrans.csproj --configuration Debug --verbosity quiet --no-restore -nologo > logs\build.log 2>&1")
        Dim silentBuildTimeout: silentBuildTimeout = 0
        Do While objExec.Status = 0
            WScript.Sleep 1000
            silentBuildTimeout = silentBuildTimeout + 1000
            If silentBuildTimeout > 120000 Then WScript.Quit 1  ' Timeout
        Loop
        If objExec.ExitCode <> 0 Then WScript.Quit 1

        ' Kiem tra executable
        Dim silentExePath: silentExePath = "bin\Debug\net8.0-windows\win-x64\autoTrans.exe"
        Call LogVBSProcess("Kiem tra executable: " & silentExePath)
        If Not objFSO.FileExists(silentExePath) Then
            Call LogVBSProcess("ERROR: Khong tim thay executable - " & silentExePath)
            WScript.Quit 1
        End If
        Call LogVBSProcess("Executable ton tai - OK")

        ' Chay app HOAN TOAN AN
        Call LogVBSProcess("Chay app silent mode: " & silentExePath)
        objShell.Run """" & silentExePath & """", 0, False

        ' Kiem tra app co chay khong sau 2 giay
        WScript.Sleep 2000
        If IsProcessRunning("autoTrans.exe") Then
            Call LogVBSProcess("XAC NHAN: autoTrans.exe da chay thanh cong trong silent mode")

            ' FORCE app len foreground bang AppActivate (silent mode)
            On Error Resume Next
            objShell.AppActivate "autoTrans"
            If Err.Number = 0 Then
                Call LogVBSProcess("Da dua app len foreground (silent mode)")
            Else
                Call LogVBSProcess("Khong the dua app len foreground - app co the bi an (silent mode)")
            End If
            On Error GoTo 0
        Else
            Call LogVBSProcess("CANH BAO: autoTrans.exe khong chay sau khi khoi dong silent mode")
        End If

        ' Thoat im lang
        Call LogVBSProcess("=== KET THUC SILENT-INTERNAL MODE ===")
        On Error GoTo 0
        WScript.Quit 0
    End If
End If
