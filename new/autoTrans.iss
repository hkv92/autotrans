; AutoTrans Installer Script - Inno Setup
; Tạo bởi: AutoTrans Team
; Phiên bản: 0.1.0

[Setup]
; Thông tin ứng dụng
AppName=Setup-autoTrans
AppVersion=0.1.0
AppVerName=AutoTrans 0.1.0
AppPublisher=AutoTrans Team
AppPublisherURL=https://github.com/autotrans
AppSupportURL=https://github.com/autotrans/issues
AppUpdatesURL=https://github.com/autotrans/releases
AppCopyright=© 2025 AutoTrans Team. All rights reserved.
VersionInfoVersion=0.1.0.0
VersionInfoCompany=AutoTrans Development Team
VersionInfoDescription=AutoTrans Setup - Translation Tool Installer
VersionInfoTextVersion=0.1.0
VersionInfoProductName=AutoTrans
VersionInfoProductVersion=0.1.0.0

; Thông tin cài đặt
DefaultDirName={autopf}\autoTrans
DefaultGroupName=autoTrans
AllowNoIcons=yes
LicenseFile=
InfoBeforeFile=
InfoAfterFile=
OutputDir=publish\installer
OutputBaseFilename=autoTrans
; SetupIconFile=icon\autotrans.ico
Compression=lzma2/ultra64
SolidCompression=yes
InternalCompressLevel=ultra64

; Yêu cầu hệ thống
MinVersion=10.0.17763
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Giao diện
WizardStyle=modern
DisableWelcomePage=no
DisableDirPage=no
DisableProgramGroupPage=no
DisableReadyPage=no
DisableFinishedPage=no
WizardImageFile=
WizardSmallImageFile=

; Quyền và bảo mật
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

; Gỡ cài đặt
UninstallDisplayIcon={app}\autoTrans.exe
UninstallDisplayName=autoTrans
CreateUninstallRegKey=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create Desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked
Name: "quicklaunchicon"; Description: "Create Quick Launch shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked; OnlyBelowVersion: 0
Name: "autostart"; Description: "Start with Windows"; GroupDescription: "Startup options:"; Flags: unchecked

[Files]
; File chính
Source: "publish\autoTrans.exe"; DestDir: "{app}"; Flags: ignoreversion
; Thư mục icon
Source: "icon\*"; DestDir: "{app}\icon"; Flags: ignoreversion recursesubdirs createallsubdirs
; File cấu hình (nếu có)
Source: "appsettings.json"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
; Start Menu
Name: "{group}\autoTrans"; Filename: "{app}\autoTrans.exe"; IconFilename: "{app}\icon\autotrans.ico"
Name: "{group}\Uninstall autoTrans"; Filename: "{uninstallexe}"

; Desktop (tùy chọn)
Name: "{autodesktop}\autoTrans"; Filename: "{app}\autoTrans.exe"; IconFilename: "{app}\icon\autotrans.ico"; Tasks: desktopicon

; Quick Launch (tùy chọn)
Name: "{userappdata}\Microsoft\Internet Explorer\Quick Launch\autoTrans"; Filename: "{app}\autoTrans.exe"; IconFilename: "{app}\icon\autotrans.ico"; Tasks: quicklaunchicon

[Registry]
; Khởi động cùng Windows (tùy chọn)
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "autoTrans"; ValueData: "{app}\autoTrans.exe"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
; Launch application after installation
Filename: "{app}\autoTrans.exe"; Description: "Launch autoTrans"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Delete log and config files when uninstalling
Type: filesandordirs; Name: "{app}\logs"
Type: filesandordirs; Name: "{app}\config"


