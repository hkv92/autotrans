' ========================================
' GIT AUTO COMMIT & PUSH - DUAL MODE
' ========================================
' Double-click: Hien thi console
' Shortcut voi tham so "silent": Chay an

Dim objShell, objFSO, objExec
Set objShell = CreateObject("WScript.Shell")
Set objFSO = CreateObject("Scripting.FileSystemObject")

' Kiem tra che do chay
Dim bSilentMode
bSilentMode = False

' Kiem tra co tham so "silent" khong
If WScript.Arguments.Count > 0 Then
    If LCase(WScript.Arguments(0)) = "silent" Then
        bSilentMode = True
    End If
End If

' Thay doi working directory
objShell.CurrentDirectory = objFSO.GetParentFolderName(WScript.ScriptFullName)

' ========================================
' CHE DO CONSOLE (Double-click)
' ========================================
If Not bSilentMode Then
    ' Neu dang chay voi wscript - chuyen sang cscript
    If InStr(LCase(WScript.FullName), "wscript") > 0 Then
        objShell.Run "cscript //nologo """ & WScript.ScriptFullName & """", 1, False
        WScript.Quit
    End If

    ' Thiet lap UTF-8 cho console
    objShell.Run "chcp 65001 >nul", 0, True

    ' Hien thi header
    WScript.Echo "========================================"
    WScript.Echo "GIT AUTO COMMIT & PUSH"
    WScript.Echo "========================================"
    WScript.Echo ""

    ' Function: Chay command va lay output
    Function RunCommand(command)
        Set objExec = objShell.Exec("cmd /c " & command & " 2>&1")
        Do While objExec.Status = 0
            WScript.Sleep 100
        Loop
        RunCommand = objExec.StdOut.ReadAll()
    End Function

    ' Function: Kiem tra Git co duoc cai dat khong
    Function CheckGitInstalled()
        On Error Resume Next
        Set objExec = objShell.Exec("git --version")
        If Err.Number <> 0 Then
            CheckGitInstalled = False
        Else
            Do While objExec.Status = 0
                WScript.Sleep 50
            Loop
            CheckGitInstalled = (objExec.ExitCode = 0)
        End If
        On Error GoTo 0
    End Function

    ' Function: Kiem tra co phai Git repository khong
    Function CheckGitRepository()
        On Error Resume Next
        Set objExec = objShell.Exec("git rev-parse --git-dir")
        If Err.Number <> 0 Then
            CheckGitRepository = False
        Else
            Do While objExec.Status = 0
                WScript.Sleep 50
            Loop
            CheckGitRepository = (objExec.ExitCode = 0)
        End If
        On Error GoTo 0
    End Function

    ' MAIN LOGIC - BAT DAU XU LY
    WScript.Echo "[~] Dang kiem tra Git installation..."
    If Not CheckGitInstalled() Then
        WScript.Echo "[ERROR] Git khong duoc cai dat hoac khong co trong PATH"
        WScript.Echo "[*] Vui long cai dat Git va thu lai"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
        WScript.Quit 1
    End If
    WScript.Echo "[OK] Git da duoc cai dat"

    WScript.Echo "[~] Dang kiem tra Git repository..."
    If Not CheckGitRepository() Then
        WScript.Echo "[ERROR] Thu muc hien tai khong phai Git repository"
        WScript.Echo "[*] Chay 'git init' de khoi tao repository"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
        WScript.Quit 1
    End If
    WScript.Echo "[OK] Git repository hop le"
    WScript.Echo ""

    ' Lay thong tin repository va branch
    WScript.Echo "[~] Dang lay thong tin repository..."

    Dim strRepoName, strRemoteUrl, strCurrentBranch
    strRemoteUrl = Trim(RunCommand("git config --get remote.origin.url"))

    If strRemoteUrl <> "" Then
        WScript.Echo "[*] Remote URL: " & strRemoteUrl
        ' Parse tên repo từ URL - cách đơn giản hơn
        Dim arrUrlParts, strRepoWithExt
        If InStr(strRemoteUrl, "/") > 0 Then
            arrUrlParts = Split(strRemoteUrl, "/")
            strRepoWithExt = arrUrlParts(UBound(arrUrlParts))
        Else
            strRepoWithExt = strRemoteUrl
        End If

        ' Loại bỏ .git nếu có
        If Right(LCase(strRepoWithExt), 4) = ".git" Then
            strRepoName = Left(strRepoWithExt, Len(strRepoWithExt) - 4)
        Else
            strRepoName = strRepoWithExt
        End If
        WScript.Echo "[OK] Repository: " & strRepoName
    Else
        WScript.Echo "[!] Khong tim thay remote origin, dung ten thu muc"
        strRepoName = objFSO.GetBaseName(objShell.CurrentDirectory)
        WScript.Echo "[*] Repository: " & strRepoName
    End If

    strCurrentBranch = Trim(RunCommand("git branch --show-current"))
    If strCurrentBranch = "" Then
        strCurrentBranch = "main"
        WScript.Echo "[!] Khong xac dinh duoc branch hien tai, dung 'main'"
    Else
        WScript.Echo "[*] Branch hien tai: " & strCurrentBranch
    End If
    WScript.Echo ""


    ' Kiem tra thay doi (bao gom ca untracked files)
    WScript.Echo "[~] Dang kiem tra thay doi..."
    Dim strStatusOutput
    strStatusOutput = Trim(RunCommand("git status --porcelain"))

    Dim bHasChanges
    bHasChanges = (strStatusOutput <> "")

    If Not bHasChanges Then
        WScript.Echo "[OK] Khong co thay doi nao can commit"
        WScript.Echo "[*] Repository da duoc dong bo"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
        WScript.Quit 0
    End If

    ' Dem so files thay doi (da co strStatusOutput tu tren)
    Dim arrStatusLines, intFileCount
    If strStatusOutput <> "" Then
        arrStatusLines = Split(strStatusOutput, vbCrLf)
        intFileCount = 0
        Dim i
        For i = 0 To UBound(arrStatusLines)
            If Trim(arrStatusLines(i)) <> "" Then
                intFileCount = intFileCount + 1
            End If
        Next
    Else
        intFileCount = 0
    End If

    WScript.Echo "[*] Tim thay " & intFileCount & " file(s) co thay doi:"
    WScript.Echo ""
    Dim strGitStatus
    strGitStatus = RunCommand("git status --short")
    WScript.Echo strGitStatus
    WScript.Echo ""

    ' Tao commit message voi timestamp
    Dim strCommitMsg
    strCommitMsg = FormatDateTime(Now, vbShortTime) & " " & FormatDateTime(Now, vbShortDate)
    WScript.Echo "[*] Commit message: """ & strCommitMsg & """"
    WScript.Echo ""

    ' Thuc hien git add
    WScript.Echo "[~] Dang them files vao staging..."
    Set objExec = objShell.Exec("git add .")
    Do While objExec.Status = 0
        WScript.Sleep 50
    Loop
    If objExec.ExitCode <> 0 Then
        WScript.Echo "[ERROR] Loi khi them files vao staging area"
        WScript.Echo "[*] Kiem tra quyen truy cap files"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
        WScript.Quit 1
    End If
    WScript.Echo "[OK] Files da duoc them vao staging"

    ' Thuc hien git commit
    WScript.Echo "[~] Dang commit..."
    Set objExec = objShell.Exec("git commit -m """ & strCommitMsg & """")
    Do While objExec.Status = 0
        WScript.Sleep 50
    Loop
    If objExec.ExitCode <> 0 Then
        WScript.Echo "[ERROR] Loi khi commit"
        WScript.Echo "[*] Kiem tra Git configuration (user.name, user.email)"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
        WScript.Quit 1
    End If
    WScript.Echo "[OK] Commit thanh cong"

    ' Kiem tra va thuc hien git push
    WScript.Echo "[~] Dang kiem tra remote origin..."
    Set objExec = objShell.Exec("git remote get-url origin")
    Do While objExec.Status = 0
        WScript.Sleep 50
    Loop

    If objExec.ExitCode <> 0 Then
        WScript.Echo "[!] Khong co remote origin de push"
        WScript.Echo "[*] Commit da hoan thanh local, nhung khong the push"
        WScript.Echo ""
        WScript.Echo "========================================"
        WScript.Echo "HOAN THANH (LOCAL ONLY)"
        WScript.Echo "========================================"
        WScript.Echo "Repository: " & strRepoName
        WScript.Echo "Message: """ & strCommitMsg & """"
        WScript.Echo "Files: " & intFileCount & " file(s) da duoc commit"
        WScript.Echo "Thoi gian: " & FormatDateTime(Now, vbGeneralDate)
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
        WScript.Quit 0
    End If

    ' Thuc hien git push - dung HEAD thay vi branch name de tranh loi encoding
    WScript.Echo "[~] Dang push len " & strCurrentBranch & "..."
    Set objExec = objShell.Exec("git push origin HEAD")
    Do While objExec.Status = 0
        WScript.Sleep 100
    Loop

    If objExec.ExitCode <> 0 Then
        WScript.Echo "[ERROR] Loi khi push len remote"
        WScript.Echo "[*] Commit da hoan thanh local, nhung push that bai"
        WScript.Echo "[*] Co the do:"
        WScript.Echo "   - Van de network"
        WScript.Echo "   - Can authentication"
        WScript.Echo "   - Branch khong ton tai tren remote"
        WScript.Echo ""
        WScript.Echo "Repository: " & strRepoName
        WScript.Echo "Message: """ & strCommitMsg & """"
        WScript.Echo ""
        WScript.Echo "Nhan Enter de thoat..."
        WScript.StdIn.ReadLine
        WScript.Quit 1
    End If

    WScript.Echo "[OK] Push thanh cong"

    ' Thong bao thanh cong
    WScript.Echo ""
    WScript.Echo "========================================"
    WScript.Echo "HOAN THANH THANH CONG!"
    WScript.Echo "========================================"
    WScript.Echo "Repository: " & strRepoName
    WScript.Echo "Branch: " & strCurrentBranch
    WScript.Echo "Message: """ & strCommitMsg & """"
    WScript.Echo "Files: " & intFileCount & " file(s) da duoc commit va push"
    WScript.Echo "Thoi gian: " & FormatDateTime(Now, vbGeneralDate)
    WScript.Echo ""
    WScript.Echo "Nhan Enter de thoat..."
    WScript.StdIn.ReadLine

' ========================================
' CHE DO SILENT (Shortcut voi tham so)
' ========================================
Else
    ' Silent mode - chay hoan toan an bang cach goi lai chinh no voi cscript
    ' Dieu nay dam bao khong co dialog nao nay tat
    objShell.Run "cscript //nologo """ & WScript.ScriptFullName & """ silent-internal", 0, True
    WScript.Quit
End If

' ========================================
' CHE DO SILENT INTERNAL (Chay voi cscript)
' ========================================
If WScript.Arguments.Count > 0 Then
    If LCase(WScript.Arguments(0)) = "silent-internal" Then
        ' Bay gio chay voi cscript - co the thuc hien Git commands an toan
        On Error Resume Next

        ' Kiem tra Git co duoc cai dat khong
        Set objExec = objShell.Exec("git --version")
        Do While objExec.Status = 0
            WScript.Sleep 50
        Loop
        If objExec.ExitCode <> 0 Then
            WScript.Quit 1
        End If

        ' Kiem tra co phai Git repository khong
        Set objExec = objShell.Exec("git rev-parse --git-dir")
        Do While objExec.Status = 0
            WScript.Sleep 50
        Loop
        If objExec.ExitCode <> 0 Then
            WScript.Quit 1
        End If

        ' Kiem tra co thay doi khong (bao gom ca untracked files)
        Dim silentStatusOutput
        Set objExec = objShell.Exec("git status --porcelain")
        Do While objExec.Status = 0
            WScript.Sleep 50
        Loop
        silentStatusOutput = Trim(objExec.StdOut.ReadAll())

        If silentStatusOutput = "" Then
            WScript.Quit 0  ' Khong co thay doi
        End If

        ' Tao commit message
        Dim silentCommitMsg
        silentCommitMsg = FormatDateTime(Now, vbShortTime) & " " & FormatDateTime(Now, vbShortDate)

        ' Thuc hien git add
        Set objExec = objShell.Exec("git add .")
        Do While objExec.Status = 0
            WScript.Sleep 50
        Loop
        If objExec.ExitCode <> 0 Then
            WScript.Quit 1
        End If

        ' Thuc hien git commit
        Set objExec = objShell.Exec("git commit -m """ & silentCommitMsg & """")
        Do While objExec.Status = 0
            WScript.Sleep 50
        Loop
        If objExec.ExitCode <> 0 Then
            WScript.Quit 1
        End If

        ' Thuc hien git push (neu co remote)
        Set objExec = objShell.Exec("git remote get-url origin")
        Do While objExec.Status = 0
            WScript.Sleep 50
        Loop

        If objExec.ExitCode = 0 Then
            ' Co remote - thuc hien push
            Set objExec = objShell.Exec("git push origin HEAD")
            Do While objExec.Status = 0
                WScript.Sleep 100
            Loop
        End If

        ' Thoat im lang
        On Error GoTo 0
        WScript.Quit
    End If
End If