' ========================================
' AUTOTRANS BUILD SCRIPT - FAST MODE
' ========================================
' TRIPLE-MODE ARCHITECTURE:
' - Double-click: Console mode
' - Shortcut "silent": Silent mode (no dialogs)
' - "silent-internal": Internal silent execution

Dim objShell, objFSO, objExec
Set objShell = CreateObject("WScript.Shell")
Set objFSO = CreateObject("Scripting.FileSystemObject")

' Check run mode
Dim bSilentMode
bSilentMode = False

' Check for "silent" parameter
If WScript.Arguments.Count > 0 Then
    If LCase(WScript.Arguments(0)) = "silent" Then
        bSilentMode = True
    End If
End If

' Change working directory to script folder
objShell.CurrentDirectory = objFSO.GetParentFolderName(WScript.ScriptFullName)

' ========================================
' MODE 1: CONSOLE (Double-click)
' ========================================
If Not bSilentMode Then
    ' Switch wscript → cscript for console
    If InStr(LCase(WScript.FullName), "wscript") > 0 Then
        objShell.Run "cscript //nologo """ & WScript.ScriptFullName & """", 1, False
        WScript.Quit
    End If

    ' Set UTF-8 for console
    objShell.Run "chcp 65001 >nul", 0, True

' ========================================
' MODE 2: SILENT (Shortcut with "silent")
' ========================================
Else
    ' Call itself with cscript and "silent-internal"
    objShell.Run "cscript //nologo """ & WScript.ScriptFullName & """ silent-internal", 0, True
    WScript.Quit
End If

' Function: Run command and check result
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

' Function: Check if file exists
Function FileExists(filePath)
    FileExists = objFSO.FileExists(filePath)
End Function

' Main execution
If Not bSilentMode Then
    WScript.Echo "========================================"
    WScript.Echo "AUTOTRANS BUILD SCRIPT - FAST MODE"
    WScript.Echo "========================================"
    WScript.Echo ""
End If

' Step 1: Kill running processes (simple & fast)
If Not bSilentMode Then
    WScript.Echo "[~] Tat tien trinh dang chay..."
End If

' Kill processes quickly - no logging overhead
objShell.Run "taskkill /f /im autoTrans.exe >nul 2>&1", 0, True
objShell.Run "taskkill /f /im dotnet.exe >nul 2>&1", 0, True
WScript.Sleep 2000

If Not bSilentMode Then
    WScript.Echo "[OK] Da tat tien trinh"
End If

' Step 2: Clean up old files
If Not bSilentMode Then
    WScript.Echo "[~] Don dep files cu..."
End If

' Create logs folder if not exists
If Not objFSO.FolderExists("logs") Then
    objFSO.CreateFolder("logs")
End If

' Delete old log files
On Error Resume Next
If objFSO.FileExists("logs\build.log") Then
    objFSO.DeleteFile("logs\build.log")
End If
If objFSO.FileExists("logs\test.log") Then
    objFSO.DeleteFile("logs\test.log")
End If

' Delete temp WPF files
Dim folder, file
Set folder = objFSO.GetFolder(".")
For Each file In folder.Files
    If InStr(file.Name, "autoTrans_") > 0 And InStr(file.Name, "_wpftmp.csproj") > 0 Then
        objFSO.DeleteFile(file.Path)
    End If
Next
On Error GoTo 0

If Not bSilentMode Then
    WScript.Echo "[OK] Don dep hoan thanh"
End If

' Step 3: Build DEBUG (FAST - skip clean/restore)
If Not bSilentMode Then
    WScript.Echo ""
    WScript.Echo "PHIEN BAN DEBUG - CHE DO PHAT TRIEN"
    WScript.Echo "[~] Dang build DEBUG..."
End If

' Build with logging
Dim buildCommand
buildCommand = "cmd /c dotnet build autoTrans.csproj --configuration Debug --verbosity quiet -nologo > logs\build.log 2>&1"
Set objExec = objShell.Exec(buildCommand)

' Simple progress indicator
Dim buildTimeout
buildTimeout = 0
Do While objExec.Status = 0
    WScript.Sleep 1000
    buildTimeout = buildTimeout + 1000

    If Not bSilentMode And buildTimeout Mod 5000 = 0 Then
        WScript.Echo "[*] Dang build... (" & (buildTimeout / 1000) & "s)"
    End If

    ' Timeout after 120 seconds
    If buildTimeout > 120000 Then
        If Not bSilentMode Then
            WScript.Echo "[ERROR] Build timeout - qua 120 giay"
        End If
        WScript.Quit 1
    End If
Loop

' Check build result
If objExec.ExitCode <> 0 Then
    If Not bSilentMode Then
        WScript.Echo "[ERROR] BUILD THAT BAI"
        WScript.Echo "[*] Kiem tra loi compile trong logs/build.log"
        WScript.Echo "[*] Hoac chay: dotnet build autoTrans.csproj --verbosity normal"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
    End If
    WScript.Quit 1
End If

' Step 4: Check if executable exists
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

' Step 5: Success - Run app
If Not bSilentMode Then
    WScript.Echo ""
    WScript.Echo "========================================"
    WScript.Echo "[OK] DEBUG BUILD THANH CONG!"
    WScript.Echo "========================================"
    WScript.Echo "[*] Duong dan: " & objShell.CurrentDirectory & "\" & exePath
    WScript.Echo "[*] Che do phat trien - Full logging voi Serilog"
    WScript.Echo ""
    WScript.Echo "Khoi chay autoTrans Debug..."
    WScript.Echo "[*] App chay nen, console tu dong"
    WScript.Echo ""
End If

' Run app
objShell.Run """" & exePath & """", 1, False

' Wait for app to start
WScript.Sleep 2000

If Not bSilentMode Then
    WScript.Echo "[OK] Console se giu mo den khi ban nhan Enter."
    WScript.Echo ""
    WScript.Echo "Nhan Enter de thoat..."
    On Error Resume Next
    WScript.StdIn.ReadLine
    On Error GoTo 0
End If

WScript.Quit 0

' ========================================
' MODE 3: SILENT-INTERNAL (Run with cscript silently)
' ========================================
If WScript.Arguments.Count > 0 Then
    If LCase(WScript.Arguments(0)) = "silent-internal" Then
        ' Running with cscript - execute silently
        On Error Resume Next

        ' Set working directory
        objShell.CurrentDirectory = objFSO.GetParentFolderName(WScript.ScriptFullName)

        ' Kill processes
        objShell.Run "taskkill /f /im autoTrans.exe >nul 2>&1", 0, True
        objShell.Run "taskkill /f /im dotnet.exe >nul 2>&1", 0, True
        WScript.Sleep 2000

        ' Clean up files
        If Not objFSO.FolderExists("logs") Then objFSO.CreateFolder("logs")
        If objFSO.FileExists("logs\build.log") Then objFSO.DeleteFile("logs\build.log")
        If objFSO.FileExists("logs\test.log") Then objFSO.DeleteFile("logs\test.log")

        ' Build DEBUG (FAST - skip clean/restore)
        Set objExec = objShell.Exec("cmd /c dotnet build autoTrans.csproj --configuration Debug --verbosity quiet -nologo > logs\build.log 2>&1")
        Dim silentBuildTimeout: silentBuildTimeout = 0
        Do While objExec.Status = 0
            WScript.Sleep 1000
            silentBuildTimeout = silentBuildTimeout + 1000
            If silentBuildTimeout > 120000 Then WScript.Quit 1  ' Timeout
        Loop
        If objExec.ExitCode <> 0 Then WScript.Quit 1

        ' Check executable
        Dim silentExePath: silentExePath = "bin\Debug\net8.0-windows\win-x64\autoTrans.exe"
        If Not objFSO.FileExists(silentExePath) Then
            WScript.Quit 1
        End If

        ' Run app silently
        objShell.Run """" & silentExePath & """", 0, False

        ' Exit silently
        On Error GoTo 0
        WScript.Quit 0
    End If
End If
