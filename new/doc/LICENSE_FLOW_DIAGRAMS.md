# 📊 LICENSE SYSTEM - FLOW DIAGRAMS

> **Sơ đồ trực quan cho các luồng hoạt động của hệ thống License**

---

## 1. APP STARTUP FLOW

```mermaid
flowchart TD
    Start([App Start]) --> CheckFile{Có license.dat?}
    
    CheckFile -->|Không| FirstInstall[First Install Flow]
    CheckFile -->|Có| ReadFile[Đọc file]
    
    ReadFile --> VerifyHMAC{HMAC Valid?}
    VerifyHMAC -->|Fail| Tampered[File bị sửa]
    VerifyHMAC -->|Pass| CheckStatus{Check Status}
    
    CheckStatus -->|Pro| ShowMain[Show MainWindow<br/>Badge: PRO]
    CheckStatus -->|Trial| CheckExpiry{Trial còn hạn?}
    CheckStatus -->|Pending| ShowExpired[TrialExpiredDialog]
    
    CheckExpiry -->|Còn| HideTray[Hide to Tray<br/>Badge: TRIAL]
    CheckExpiry -->|Hết| ShowExpired
    
    Tampered --> RestoreSheet[Restore từ Sheet]
    
    FirstInstall --> CheckSheet{Check Sheet<br/>30s timeout}
    CheckSheet -->|Found Pro| CreatePro[Tạo file Pro]
    CheckSheet -->|Found Trial| CreateTrial[Tạo file Trial]
    CheckSheet -->|Not Found| NewTrial[Tạo Trial mới<br/>+ Sync Sheet]
    
    CreatePro --> ShowMain
    CreateTrial --> HideTray
    NewTrial --> HideTray
    
    RestoreSheet --> CheckSheet
    
    ShowExpired -->|Close| Exit([Exit App])
    ShowExpired -->|Register| RegFlow[Registration Flow]
    
    style ShowMain fill:#4CAF50
    style HideTray fill:#FF6F00
    style Exit fill:#F44336
    style Tampered fill:#F44336
```

---

## 2. REGISTRATION FLOW

```mermaid
flowchart TD
    Start([User nhập Email]) --> Validate{Email valid?}
    
    Validate -->|No| Disabled[Button Disabled]
    Validate -->|Yes| Enabled[Button Enabled]
    
    Enabled --> Click[Click 'Đăng ký PRO']
    Click --> CheckHW{Check Hardware_ID<br/>trong Sheet}
    
    CheckHW -->|Not Found| Block1[❌ BLOCK<br/>'Máy chưa đăng ký']
    CheckHW -->|Found| CheckStatus{Check Status}
    
    CheckStatus -->|Trial| NewReg[New Registration]
    CheckStatus -->|Pending| PendingReg[Pending Registration]
    CheckStatus -->|Pro| CheckEmail{Email trùng?}
    
    CheckEmail -->|Yes| Reactivate[Re-activation Mode]
    CheckEmail -->|No| Block2[❌ BLOCK<br/>'Email khác']
    
    NewReg --> WriteSheet[Write Sheet:<br/>Email, Key, Pending]
    PendingReg --> UpdateSheet[Update Sheet:<br/>Key mới, Expiry mới]
    Reactivate --> UseOldKey[Dùng Key cũ]
    
    WriteSheet --> OpenDialog[Open ActivationDialog]
    UpdateSheet --> OpenDialog
    UseOldKey --> OpenDialog
    
    OpenDialog --> ActivationFlow[Activation Flow]
    
    style Block1 fill:#F44336
    style Block2 fill:#F44336
    style OpenDialog fill:#2196F3
```

---

## 3. ACTIVATION FLOW

```mermaid
flowchart TD
    Start([ActivationDialog Opened]) --> StartTimer[Start 10-min Timer]
    StartTimer --> WaitKey[Chờ User nhập Key]
    
    WaitKey --> Timeout{10 phút?}
    Timeout -->|Yes| AutoClose[Auto Close<br/>DialogResult=false]
    
    WaitKey --> ClickActivate[Click 'Kích hoạt']
    ClickActivate --> ValidateFormat{Format valid?<br/>KEY-XXXX-XXXX-XXXX-XXXX}
    
    ValidateFormat -->|No| Error1[Show Error:<br/>'Format sai']
    ValidateFormat -->|Yes| CheckSheet{Check Key<br/>trong Sheet}
    
    CheckSheet -->|Not Found| Error2[Show Error:<br/>'Key không hợp lệ']
    CheckSheet -->|Found| VerifyExpiry{Key còn hạn?<br/>10 phút}
    
    VerifyExpiry -->|No| Error3[Show Error:<br/>'Key hết hạn']
    VerifyExpiry -->|Yes| VerifyHash{Hash valid?}
    
    VerifyHash -->|No| Error4[Show Error:<br/>'Key không hợp lệ']
    VerifyHash -->|Yes| Activate[✅ ACTIVATE]
    
    Activate --> UpdateFile[Update license.dat<br/>Status=Pro]
    UpdateFile --> UpdateSheet[Update Sheet<br/>Status=Pro, Pro_Time]
    UpdateSheet --> Success[DialogResult=true<br/>Close]
    
    Success --> MainUpdate[MainWindow Update UI<br/>Badge: PRO]
    
    AutoClose --> Back[Quay lại Dialog trước]
    Error1 --> WaitKey
    Error2 --> WaitKey
    Error3 --> WaitKey
    Error4 --> WaitKey
    
    style Activate fill:#4CAF50
    style Success fill:#4CAF50
    style MainUpdate fill:#4CAF50
    style Error1 fill:#F44336
    style Error2 fill:#F44336
    style Error3 fill:#F44336
    style Error4 fill:#F44336
```

---

## 4. DEACTIVATION FLOW

```mermaid
flowchart TD
    Start([User Click Badge PRO]) --> OpenPro[Open ProInfoDialog]
    OpenPro --> ShowInfo[Hiển thị:<br/>Email, Activated Date]
    
    ShowInfo --> Action{User Action}
    Action -->|Close| Continue[Continue Pro]
    Action -->|Deactivate| Confirm[Open DeactivateConfirmDialog]
    
    Confirm --> ConfirmAction{User Action}
    ConfirmAction -->|Cancel| Continue
    ConfirmAction -->|Confirm| Delete[Xóa license.dat]
    
    Delete --> CreateTrial[Tạo Trial mới<br/>1 phút]
    CreateTrial --> UpdateUI[Update UI<br/>Badge: TRIAL]
    UpdateUI --> ShowMain[Show MainWindow<br/>Trial Mode]
    
    style Delete fill:#FF6F00
    style CreateTrial fill:#FF6F00
    style UpdateUI fill:#FF6F00
```

---

## 5. FILE TAMPERING DETECTION

```mermaid
flowchart TD
    Start([Timer Check<br/>Mỗi 1 giây]) --> CheckFile{File exists?}
    
    CheckFile -->|No| Missing[File Missing]
    CheckFile -->|Yes| ReadFile[Đọc file]
    
    ReadFile --> VerifyHMAC{HMAC Valid?}
    VerifyHMAC -->|Fail| Tampered[File Tampered]
    VerifyHMAC -->|Pass| Continue[Continue Normal]
    
    Missing --> Restore[Restore từ Sheet]
    Tampered --> Restore
    
    Restore --> CheckSheet{Check Sheet<br/>by Hardware_ID}
    CheckSheet -->|Found Pro| RecreatePro[Recreate file Pro]
    CheckSheet -->|Found Trial| RecreateTrial[Recreate file Trial]
    CheckSheet -->|Not Found| NewTrial[Tạo Trial mới]
    
    RecreatePro --> UpdateUI1[Update UI: PRO]
    RecreateTrial --> UpdateUI2[Update UI: TRIAL]
    NewTrial --> UpdateUI2
    
    UpdateUI1 --> RestartTimer[Restart Timer]
    UpdateUI2 --> RestartTimer
    
    style Missing fill:#F44336
    style Tampered fill:#F44336
    style Restore fill:#FF9800
```

---

## 6. DIALOG NAVIGATION

```mermaid
flowchart TD
    Start([App Running]) --> State{Current State}
    
    State -->|Trial Active| ClickTrial[Click Badge TRIAL]
    State -->|Trial Expired| ShowExpired[TrialExpiredDialog]
    State -->|Pro Active| ClickPro[Click Badge PRO]
    
    ClickTrial --> TrialStatus[TrialStatusDialog]
    TrialStatus --> TSAction{User Action}
    TSAction -->|Close| Continue1[Continue Trial]
    TSAction -->|Register| CheckHW1[Check Hardware_ID]
    
    ShowExpired --> TEAction{User Action}
    TEAction -->|Close| Exit([Exit App])
    TEAction -->|Register| CheckHW2[Check Hardware_ID]
    
    CheckHW1 --> RegResult{Result}
    CheckHW2 --> RegResult
    
    RegResult -->|Block| ShowError[Show Error Message]
    RegResult -->|Success| Activation[ActivationDialog]
    
    Activation --> ActResult{Result}
    ActResult -->|Timeout| BackDialog[Quay lại Dialog trước]
    ActResult -->|Close| BackDialog
    ActResult -->|Success| ProInfo[ProInfoDialog]
    
    ClickPro --> ProInfo
    ProInfo --> PIAction{User Action}
    PIAction -->|Close| Continue2[Continue Pro]
    PIAction -->|Deactivate| DeactivateConfirm[DeactivateConfirmDialog]
    
    DeactivateConfirm --> DCAction{User Action}
    DCAction -->|Cancel| Continue2
    DCAction -->|Confirm| ResetTrial[Reset to Trial]
    
    ResetTrial --> UpdateMain[Update MainWindow<br/>Badge: TRIAL]
    
    ShowError --> TrialStatus
    BackDialog --> TrialStatus
    BackDialog --> ShowExpired
    
    style Exit fill:#F44336
    style ShowError fill:#F44336
    style ProInfo fill:#4CAF50
    style UpdateMain fill:#FF6F00
```

---

## 7. GOOGLE SHEETS SYNC

```mermaid
flowchart TD
    Start([Sheet Operation]) --> OpType{Operation Type}
    
    OpType -->|First Install| WriteAuto[WriteAutoTrialAsync]
    OpType -->|Check Status| CheckStatus[CheckStatusByHardwareAsync]
    OpType -->|Register| WriteActivation[WriteActivationRequestAsync]
    OpType -->|Update Pending| UpdatePending[UpdatePendingActivationRequestAsync]
    OpType -->|Activate| UpdatePro[UpdateProStatusAsync]
    OpType -->|Check Email| CheckEmail[CheckEmailAndHardwareAsync]
    
    WriteAuto --> SearchHW1{Search Hardware_ID}
    SearchHW1 -->|Found| UpdateRow1[Update existing row]
    SearchHW1 -->|Not Found| AppendRow1[Append new row]
    
    CheckStatus --> SearchHW2{Search Hardware_ID}
    SearchHW2 -->|Found| ReturnData1[Return: Status, Email, Key, etc.]
    SearchHW2 -->|Not Found| ReturnNull1[Return: Not Found]
    
    WriteActivation --> SearchHW3{Search Hardware_ID}
    SearchHW3 -->|Found| UpdateRow2[Update: Email, Key, Pending]
    SearchHW3 -->|Not Found| AppendRow2[Append new row]
    
    UpdatePending --> SearchEmail{Search Email}
    SearchEmail -->|Found| UpdateRow3[Update: Key, Expiry]
    SearchEmail -->|Not Found| ReturnFalse[Return: false]
    
    UpdatePro --> SearchHW4{Search Hardware_ID + Email}
    SearchHW4 -->|Found| UpdateRow4[Update: Status=Pro, Pro_Time]
    SearchHW4 -->|Not Found| ReturnFalse
    
    CheckEmail --> SearchHW5{Search Hardware_ID}
    SearchHW5 -->|Found| ReturnData2[Return: Email, Key, Status]
    SearchHW5 -->|Not Found| ReturnNull2[Return: Not Found]
    
    UpdateRow1 --> Success1[Success]
    AppendRow1 --> Success1
    UpdateRow2 --> Success2[Success]
    AppendRow2 --> Success2
    UpdateRow3 --> Success3[Success]
    UpdateRow4 --> Success4[Success]
    
    style Success1 fill:#4CAF50
    style Success2 fill:#4CAF50
    style Success3 fill:#4CAF50
    style Success4 fill:#4CAF50
    style ReturnFalse fill:#F44336
```

---

## 8. SECURITY LAYERS

```mermaid
flowchart TD
    Start([User Action]) --> Layer1{Layer 1:<br/>Blocking Gate}
    
    Layer1 -->|Trial Expired| Block1[❌ Block<br/>Show TrialExpiredDialog]
    Layer1 -->|Valid| Layer2{Layer 2:<br/>UI State Sync}
    
    Layer2 -->|Mismatch| UpdateUI[Update UI<br/>Match License State]
    Layer2 -->|Match| Layer3{Layer 3:<br/>Periodic Validation}
    
    Layer3 -->|Every 5 min| Revalidate[Re-validate License]
    Revalidate --> Invalid1{Valid?}
    Invalid1 -->|No| Block2[❌ Block<br/>Reset to Trial]
    Invalid1 -->|Yes| Layer4{Layer 4:<br/>Action-Level Check}
    
    Layer3 -->|Not Time| Layer4
    
    Layer4 -->|Hotkey| CheckLicense1{License Valid?}
    CheckLicense1 -->|No| Block3[❌ Block Hotkey]
    CheckLicense1 -->|Yes| Layer5{Layer 5:<br/>UI Integrity Check}
    
    Layer4 -->|Other| Layer5
    
    Layer5 -->|Every 30s| CheckTamper{File Tampered?}
    CheckTamper -->|Yes| Restore[Restore từ Sheet]
    CheckTamper -->|No| Allow[✅ Allow Action]
    
    Layer5 -->|Not Time| Allow
    
    UpdateUI --> Layer3
    Restore --> Layer3
    
    style Block1 fill:#F44336
    style Block2 fill:#F44336
    style Block3 fill:#F44336
    style Allow fill:#4CAF50
```

---

## 9. KEY LIFECYCLE

```mermaid
flowchart LR
    Start([Admin tạo Key]) --> Generate[Generate Key<br/>SHA256 hash]
    Generate --> Write[Write to Sheet:<br/>Key, Expiry 10 min]
    
    Write --> Send[Gửi Key cho User]
    Send --> UserInput[User nhập Key]
    
    UserInput --> Verify{Verify}
    Verify -->|Format sai| Error1[❌ Error]
    Verify -->|Hết hạn| Error2[❌ Error]
    Verify -->|Hash sai| Error3[❌ Error]
    Verify -->|Valid| Activate[✅ Activate]
    
    Activate --> UpdateSheet[Update Sheet:<br/>Status=Pro]
    UpdateSheet --> UpdateFile[Update File:<br/>Status=Pro]
    UpdateFile --> Done([Pro Active])
    
    Error1 --> Retry{Retry?}
    Error2 --> NewKey[Admin tạo Key mới]
    Error3 --> Retry
    
    Retry -->|Yes| UserInput
    Retry -->|No| Cancel([Cancel])
    
    NewKey --> Generate
    
    style Activate fill:#4CAF50
    style Done fill:#4CAF50
    style Error1 fill:#F44336
    style Error2 fill:#F44336
    style Error3 fill:#F44336
```

---

## 10. HARDWARE ID GENERATION

```mermaid
flowchart TD
    Start([Generate Hardware ID]) --> Collect[Thu thập thông tin]
    
    Collect --> CPU[CPU ID + Name]
    Collect --> MB[Motherboard Serial<br/>Manufacturer, Product]
    Collect --> BIOS[BIOS Serial<br/>Version, Manufacturer]
    Collect --> Disk[All Physical Disk Serials]
    Collect --> MAC[All Physical MAC Addresses]
    Collect --> UUID[System UUID]
    Collect --> Win[Windows Product ID]
    
    CPU --> Combine[Combine All]
    MB --> Combine
    BIOS --> Combine
    Disk --> Combine
    MAC --> Combine
    UUID --> Combine
    Win --> Combine
    
    Combine --> Hash[SHA256 Hash]
    Hash --> Format[Format: HW-XXXXXXXX...]
    Format --> Done([Hardware ID])
    
    style Done fill:#4CAF50
```

---

**📅 Ngày tạo:** 2025-10-16  
**✍️ Tác giả:** AutoTrans Team  
**📝 Phiên bản:** 1.0

