# 🔐 LICENSE SYSTEM - TIẾN ĐỘ VÀ NHIỆM VỤ

**Ngày bắt đầu**: 2025-01-15  
**Tiến độ**: 70% hoàn thành  
**Commit cuối**: `140d898` - Phase 2+3(partial)

---

## 📋 YÊU CẦU HỆ THỐNG (ĐÃ XÁC NHẬN)

### Flow người dùng:

1. **Lần đầu cài app**: Tự động kích hoạt trial 1 ngày
2. **Click nút "Trial"**: Hiện TrialStatusDialog (countdown, email, nút "Đăng ký PRO")
3. **Click "Đăng ký PRO"**: Mở ActivationDialog
   - Hiện SĐT/Zalo: 0376838024 (click để copy)
   - Email tự động điền từ dialog trước
   - Generate key ngay → Gửi về Google Sheets
   - Key valid 10 phút
   - User nhập key → Verify → Activate
4. **Sau activate**: Badge "Trial" → "PRO" (màu xanh), tooltip hiện email
5. **Trial hết hạn**: Hiện TrialExpiredDialog (bắt buộc đăng ký, không cho đóng)

### Technical specs:

- **Trial**: 1 ngày, lưu AppData + Registry (chống reinstall)
- **Hardware ID**: CPU + Motherboard + Disk → `HW-XXXXXXXXXXXXXXXX`
- **License Key**: `KEY-XXXX-XXXX-XXXX-XXXX` (10 phút expiry)
- **Key generation**: hash(email + hardwareId + timestamp + secret)
- **1 key = 1 máy**: Key liên kết với hardware ID
- **Google Sheets**: Lưu email, hardware_id, key, status, timestamps

---

## ✅ ĐÃ HOÀN THÀNH (70%)

### **Phase 1: Core Services** ✅ (100%)

**Location**: `new/Services/License/`

1. **HardwareIdService.cs** ✅
   - `GetHardwareId()`: Detect CPU + Motherboard + Disk → HW-XXXXXXXXXXXXXXXX
   - `VerifyHardwareId()`: Check hardware match
   - Uses System.Management package for WMI queries

2. **TrialManager.cs** ✅
   - `StartTrial()`: Khởi tạo trial 1 ngày
   - `IsTrialActive()`: Check còn hạn không
   - `IsTrialExpired()`: Check hết hạn
   - `GetRemainingTime()`: Tính thời gian còn lại
   - Lưu `trial.dat` trong AppData (encrypted - TODO Phase 6)

3. **LicenseService.cs** ✅
   - `GenerateKey(email, hardwareId)`: Tạo key format KEY-XXXX-XXXX-XXXX-XXXX
   - `VerifyKey(email, key, hardwareId, timestamp)`: Verify offline
   - `SaveLicense(email, key, hardwareId)`: Lưu license vĩnh viễn
   - `LoadLicense()`: Đọc license từ file
   - `IsActivated()`: Check đã activate chưa

4. **RegistryService.cs** ✅
   - `SaveInstallDate()`: Lưu vào HKLM\SOFTWARE\AutoTrans
   - `GetInstallDate()`: Đọc từ Registry
   - `IsFirstInstall()`: Check lần đầu
   - `VerifyHardwareId()`: Anti-piracy check
   - `DetectReinstall()`: Phát hiện gỡ cài lại

**DI Registration**: Đã đăng ký trong `App.xaml.cs` ✅

---

### **Phase 2: Google Sheets Integration** ✅ (100%)

**Location**: `new/Services/License/GoogleSheetsService.cs`

**Packages đã thêm**:
- Google.Apis.Sheets.v4 (v1.68.0.3498)
- Google.Apis.Auth (v1.68.0)

**Methods**:
1. `WriteTrialDataAsync(email, hardwareId)` ✅
   - Ghi thông tin khi start trial
   - Status = "Trial"

2. `WriteActivationRequestAsync(email, hardwareId, key, expiryTime)` ✅
   - Ghi khi user nhận key
   - Status = "Pending"

3. `UpdateActivationStatusAsync(email, hardwareId)` ✅
   - Update Status = "Activated" sau khi verify thành công

**Credentials**: Tự động tìm file JSON trong `json key/` folder

**Sheet columns**:
```
A: Timestamp
B: Email
C: Hardware_ID
D: Key
E: Expiry_Time
F: Status (Trial/Pending/Activated)
G: Activated_Time
H: Payment_Note
I: IP_Address
```

**TODO**: Cập nhật `SPREADSHEET_ID` trong code (dòng 21)

---

### **Phase 3: UI Dialogs** 🔄 (50%)

**Location**: `new/Views/License/`

#### **1. TrialStatusDialog** ✅ (100%)

**Files**:
- `TrialStatusDialog.xaml` ✅
- `TrialStatusDialog.xaml.cs` ✅

**Features**:
- Hiện thời gian trial còn lại (countdown timer)
- Input email
- Nút "Đăng ký PRO" → Validate email → Mở ActivationDialog
- Nút "Đóng"
- Design: Header xanh #2196F3, emoji 🎉

**Properties**:
- `UserEmail`: Email user nhập
- `ShouldOpenActivationDialog`: Flag để mở dialog tiếp

#### **2. ActivationDialog** 🔄 (50%)

**Files**:
- `ActivationDialog.xaml` ✅
- `ActivationDialog.xaml.cs` ❌ **CHƯA TẠO - QUAN TRỌNG!**

**XAML có sẵn**:
- Phone/Zalo: 0376838024 (clickable để copy)
- Email input (readonly)
- Key input (CharacterCasing=Upper, MaxLength=23)
- Nút "Kích hoạt" + "Đóng"
- Instructions box (4 bước hướng dẫn)
- Design: Header xanh lá #4CAF50, emoji 💎

**CODE-BEHIND CẦN LÀM** (ưu tiên cao!):
```csharp
// Constructor cần:
- HardwareIdService
- LicenseService
- GoogleSheetsService
- TrialManager

// OnLoaded:
1. Generate key ngay khi mở dialog
2. Gửi key về Google Sheets (WriteActivationRequestAsync)
3. Set email từ dialog trước (readonly)
4. Start 10-minute timer

// ActivateButton_Click:
1. Validate key format
2. Verify key (LicenseService.VerifyKey)
3. Check expiry time
4. Save license (LicenseService.SaveLicense)
5. Update Sheets status = "Activated"
6. Invalidate trial (TrialManager.InvalidateTrial)
7. DialogResult = true, Close

// PhoneNumber_Click:
- Copy "0376838024" to clipboard
- Show tooltip "Đã copy!"

// Timer_Tick (10 phút):
- Check expiry
- Nếu hết hạn → MessageBox → Close dialog
```

#### **3. TrialExpiredDialog** ❌ (0% - Chưa tạo)

**Cần tạo**:
- `TrialExpiredDialog.xaml`
- `TrialExpiredDialog.xaml.cs`

**Design**:
```
┌────────────────────────────────────────┐
│  ⏰ Trial đã hết hạn                   │
├────────────────────────────────────────┤
│                                        │
│  Thời gian dùng thử đã kết thúc.      │
│  Nâng cấp PRO để tiếp tục sử dụng.    │
│                                        │
│  💎 Giá: 30,000đ - VĨNH VIỄN          │
│                                        │
│  📧 Email của bạn:                     │
│  ┌────────────────────────────────┐   │
│  │ user@email.com                 │   │
│  └────────────────────────────────┘   │
│                                        │
│     [📞 Đăng ký PRO]                   │
│     (KHÔNG CÓ NÚT ĐÓNG!)               │
└────────────────────────────────────────┘
```

**Features**:
- Header đỏ/cam cảnh báo
- Email input
- Nút "Đăng ký PRO" → Mở ActivationDialog
- **KHÔNG cho đóng dialog** (block app cho đến khi activate)
- Override `OnClosing` để prevent close

#### **4. ProInfoDialog** ❌ (0% - Chưa tạo)

**Cần tạo**:
- `ProInfoDialog.xaml`
- `ProInfoDialog.xaml.cs`

**Design**:
```
┌────────────────────────────────────────┐
│  ✅ autoTrans PRO                      │
├────────────────────────────────────────┤
│                                        │
│  Trạng thái: KÍCH HOẠT                │
│                                        │
│  📧 Email: user@email.com              │
│  📅 Ngày kích hoạt: 2025-01-15         │
│  🖥️ Hardware ID: HW-ABC123...          │
│                                        │
│     [Đóng]                             │
└────────────────────────────────────────┘
```

**Features**:
- Header xanh lá #4CAF50
- Hiện thông tin license từ LicenseService.GetLicenseInfo()
- Nút "Đóng"

---

## 🔜 CÒN LẠI (30%)

### **Phase 3 (còn 50%)** - ƯU TIÊN CAO

1. **Code ActivationDialog.xaml.cs** (Quan trọng nhất!)
   - Logic generate key, verify, save license
   - Integration với Google Sheets
   - Timer 10 phút
   - Copy phone number

2. **Create TrialExpiredDialog**
   - XAML + code-behind
   - Block close dialog

3. **Create ProInfoDialog**
   - XAML + code-behind
   - Show license info

---

### **Phase 4: Title Bar Badge** (Chưa bắt đầu)

**Location**: `new/Views/MainWindow.xaml`

**Thay đổi cần làm**:

1. **Thay icon Info bằng Trial/PRO badge**:

**Current** (dòng 11-55):
```xaml
<Button x:Name="InfoButton" ... >
    <TextBlock Text="&#xE946;" FontFamily="Segoe MDL2 Assets" />
</Button>
```

**Change to**:
```xaml
<Button x:Name="StatusButton" Click="StatusButton_Click">
    <Border x:Name="StatusBadge" 
            Background="#FF9800" 
            CornerRadius="3" 
            Padding="5,2">
        <TextBlock x:Name="StatusText" 
                   Text="TRIAL" 
                   Foreground="White" 
                   FontSize="10" 
                   FontWeight="Bold"/>
    </Border>
</Button>
```

2. **Code-behind** (`MainWindow.xaml.cs`):

```csharp
private LicenseService _licenseService;
private TrialManager _trialManager;

// OnLoaded:
private void UpdateStatusButton()
{
    if (_licenseService.IsActivated())
    {
        // PRO mode
        StatusText.Text = "PRO";
        StatusBadge.Background = new SolidColorBrush(Color.FromRgb(76, 175, 80)); // #4CAF50
        
        var license = _licenseService.GetLicenseInfo();
        StatusButton.ToolTip = $"PRO - {license.Email}";
    }
    else
    {
        // Trial mode
        StatusText.Text = "TRIAL";
        StatusBadge.Background = new SolidColorBrush(Color.FromRgb(255, 152, 0)); // #FF9800
        
        var remaining = _trialManager.GetRemainingTime();
        StatusButton.ToolTip = $"Trial - Còn {(int)remaining.TotalHours}h";
    }
}

private void StatusButton_Click(object sender, RoutedEventArgs e)
{
    if (_licenseService.IsActivated())
    {
        // Show PRO info dialog
        var dialog = new ProInfoDialog(_licenseService);
        dialog.Owner = this;
        dialog.ShowDialog();
    }
    else
    {
        // Show Trial status dialog
        var dialog = new TrialStatusDialog(_logger, _trialManager);
        dialog.Owner = this;
        if (dialog.ShowDialog() == true && dialog.ShouldOpenActivationDialog)
        {
            // Open activation dialog
            var activationDialog = new ActivationDialog(...);
            activationDialog.Owner = this;
            if (activationDialog.ShowDialog() == true)
            {
                // Activated successfully
                UpdateStatusButton();
            }
        }
    }
}
```

3. **Inject services** vào MainWindow constructor (trong DI)

---

### **Phase 5: Startup Flow Integration** (Chưa bắt đầu)

**Location**: `new/App.xaml.cs` - Method `OnStartup`

**Logic cần thêm** (TRƯỚC khi show MainWindow):

```csharp
protected override void OnStartup(StartupEventArgs e)
{
    try
    {
        // ... existing code (mutex, logging, DI) ...
        
        _serviceProvider = services.BuildServiceProvider();
        
        // === LICENSE CHECK - THÊM VÀO ĐÂY ===
        var licenseService = _serviceProvider.GetRequiredService<LicenseService>();
        var trialManager = _serviceProvider.GetRequiredService<TrialManager>();
        var registryService = _serviceProvider.GetRequiredService<RegistryService>();
        
        Log.Information("🔐 LICENSE: Checking license status...");
        
        // 1. Check đã activate chưa
        if (licenseService.IsActivated())
        {
            Log.Information("✅ LICENSE: App is activated (PRO)");
            // Continue normal startup
        }
        // 2. Check trial
        else if (trialManager.IsTrialActive())
        {
            var remaining = trialManager.GetRemainingTime();
            Log.Information("⏰ LICENSE: Trial active - Remaining: {Hours}h {Minutes}m", 
                (int)remaining.TotalHours, remaining.Minutes);
            // Continue normal startup với Trial badge
        }
        // 3. Trial expired
        else if (trialManager.IsTrialExpired())
        {
            Log.Warning("❌ LICENSE: Trial expired - Showing activation dialog");
            
            // Show TrialExpiredDialog (blocking)
            var expiredDialog = _serviceProvider.GetRequiredService<TrialExpiredDialog>();
            if (expiredDialog.ShowDialog() != true)
            {
                // User không activate → Thoát app
                Log.Information("❌ LICENSE: User declined activation - Exiting");
                Shutdown();
                return;
            }
            
            // User activated → Continue
            Log.Information("✅ LICENSE: User activated successfully");
        }
        // 4. First install
        else if (!trialManager.HasTrialFile())
        {
            Log.Information("🎉 LICENSE: First install - Starting trial");
            
            // Start trial
            trialManager.StartTrial();
            
            // Save to Registry
            var hardwareService = _serviceProvider.GetRequiredService<HardwareIdService>();
            var hwId = hardwareService.GetHardwareId();
            registryService.SaveInstallDate(DateTime.UtcNow, hwId);
            
            // Optional: Ghi trial vào Sheets
            var sheetsService = _serviceProvider.GetRequiredService<GoogleSheetsService>();
            _ = sheetsService.WriteTrialDataAsync("trial@autotrans", hwId);
        }
        
        // === END LICENSE CHECK ===
        
        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        // ... rest of startup code ...
```

**Anti-piracy check**:
```csharp
// Sau khi load trial data, check reinstall
if (trialManager.HasTrialFile())
{
    var trialData = trialManager.GetTrialInfo();
    if (trialData != null)
    {
        var isReinstall = registryService.DetectReinstall(trialData.StartDate);
        if (isReinstall)
        {
            Log.Warning("⚠️ ANTI-PIRACY: Reinstall detected - Blocking trial");
            // Show TrialExpiredDialog ngay
        }
    }
}
```

---

### **Phase 6: Testing & Polish** (Chưa bắt đầu)

1. **Test trial flow**:
   - Cài app lần đầu → Auto start trial
   - Click "Trial" → Dialog hiện countdown đúng
   - Trial hết hạn → Block app

2. **Test activation flow**:
   - Click "Đăng ký PRO" → Generate key → Gửi Sheets
   - Nhập key → Verify → Save license
   - Sheets update status = "Activated"
   - Badge "Trial" → "PRO"

3. **Test anti-piracy**:
   - Gỡ cài app → Cài lại → Không cho trial mới
   - Copy license sang máy khác → Báo lỗi hardware mismatch

4. **Encryption** (Optional):
   - AES-256 cho `trial.dat` và `license.dat`
   - Derive key từ hardware ID

5. **Bug fixes & polish**:
   - UI/UX tweaks
   - Error handling
   - Logging cleanup

---

## 📂 CẤU TRÚC PROJECT

```
new/
├── Services/
│   ├── License/
│   │   ├── HardwareIdService.cs ✅
│   │   ├── TrialManager.cs ✅
│   │   ├── LicenseService.cs ✅
│   │   ├── RegistryService.cs ✅
│   │   └── GoogleSheetsService.cs ✅
│   ├── TranslationService.cs (existing)
│   └── ... (other services)
├── Views/
│   ├── License/
│   │   ├── TrialStatusDialog.xaml ✅
│   │   ├── TrialStatusDialog.xaml.cs ✅
│   │   ├── ActivationDialog.xaml ✅
│   │   ├── ActivationDialog.xaml.cs ❌ TODO
│   │   ├── TrialExpiredDialog.xaml ❌ TODO
│   │   ├── TrialExpiredDialog.xaml.cs ❌ TODO
│   │   ├── ProInfoDialog.xaml ❌ TODO
│   │   └── ProInfoDialog.xaml.cs ❌ TODO
│   ├── MainWindow.xaml (need modify)
│   ├── MainWindow.xaml.cs (need modify)
│   └── ... (other views)
├── App.xaml.cs (need modify - startup flow)
└── autoTrans.csproj ✅

json key/
└── autotrans-*.json (Google Service Account credentials)
```

---

## 🎯 HƯỚNG DẪN SESSION MỚI

### **Bước 1: Đọc context**
```
Đọc file này: LICENSE_SYSTEM_TODO.md
```

### **Bước 2: Ưu tiên công việc** (theo thứ tự):

1. **ActivationDialog.xaml.cs** (CRITICAL)
   - Generate key logic
   - Verify logic
   - Google Sheets integration
   - 10-minute timer

2. **TrialExpiredDialog** (HIGH)
   - XAML + code-behind
   - Block close

3. **ProInfoDialog** (MEDIUM)
   - XAML + code-behind
   - Show info

4. **Title Bar Badge** (HIGH)
   - Modify MainWindow.xaml
   - Update MainWindow.xaml.cs

5. **Startup Flow** (HIGH)
   - Modify App.xaml.cs
   - License check logic

6. **Testing** (HIGH)
   - Test toàn bộ flow
   - Fix bugs

### **Bước 3: Build & test sau mỗi phase**

```bash
taskkill /F /IM autoTrans.exe
dotnet build "C:\Users\hokha\Máy tính\autotrans\new\autoTrans.csproj" --configuration Debug
```

### **Bước 4: Google Sheets setup**

1. Update `SPREADSHEET_ID` trong `GoogleSheetsService.cs` (dòng 21)
2. Đặt JSON credentials vào `json key/` folder
3. Share Sheet với service account email

---

## 🔑 KEY INFORMATION

**Contact info**: SĐT/Zalo: 0376838024  
**Price**: 30,000đ  
**Trial period**: 1 ngày  
**Key format**: KEY-XXXX-XXXX-XXXX-XXXX  
**Key expiry**: 10 phút  
**Hardware ID format**: HW-XXXXXXXXXXXXXXXX  

---

## ⚠️ LƯU Ý QUAN TRỌNG

1. **Theo RULES.md**: Build sau mỗi lần sửa code
2. **Secret key**: Đã dùng machine name (không hardcode)
3. **Credentials**: `json key/` folder đã ignore trong .gitignore
4. **Commit message**: Hoàn toàn tiếng Việt
5. **DI Registration**: Cần đăng ký dialogs trong App.xaml.cs khi tạo
6. **Anti-piracy**: Registry check ở HKLM (cần admin rights)

---

## 📊 ESTIMATE

**Phase 3 còn lại**: 2-3 giờ  
**Phase 4**: 1 giờ  
**Phase 5**: 1-2 giờ  
**Phase 6**: 1-2 giờ  
**Total**: 5-8 giờ

**Complexity**: Trung bình - Cao (nhiều integration points)

---

**Last updated**: 2025-01-15  
**Commit**: `140d898`  
**Next milestone**: Complete Phase 3 dialogs
