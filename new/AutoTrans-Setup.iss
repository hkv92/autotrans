; AutoTrans Installer Script - Inno Setup
; Tạo bởi: AutoTrans Team
; Phiên bản: 0.1.0

[Setup]
; Thông tin ứng dụng
AppName=AutoTrans
AppVersion=0.1.0
AppVerName=AutoTrans 0.1.0
AppPublisher=AutoTrans Team
AppPublisherURL=https://github.com/autotrans
AppSupportURL=https://github.com/autotrans/issues
AppUpdatesURL=https://github.com/autotrans/releases
AppCopyright=© 2025 AutoTrans Team. All rights reserved.

; Thông tin cài đặt
DefaultDirName={autopf}\AutoTrans
DefaultGroupName=AutoTrans
AllowNoIcons=yes
LicenseFile=
InfoBeforeFile=
InfoAfterFile=
OutputDir=publish\installer
OutputBaseFilename=AutoTrans-Setup-v0.1.0
SetupIconFile=icon\autotrans.ico
Compression=lzma2/ultra64
SolidCompression=yes
InternalCompressLevel=ultra64

; Yêu cầu hệ thống
MinVersion=10.0.17763
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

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
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog

; Gỡ cài đặt
UninstallDisplayIcon={app}\autoTrans.exe
UninstallDisplayName=AutoTrans
CreateUninstallRegKey=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create Desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked
Name: "quicklaunchicon"; Description: "Create Quick Launch shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked; OnlyBelowVersion: 6.1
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
Name: "{group}\AutoTrans"; Filename: "{app}\autoTrans.exe"; IconFilename: "{app}\icon\autotrans.ico"
Name: "{group}\Uninstall AutoTrans"; Filename: "{uninstallexe}"

; Desktop (tùy chọn)
Name: "{autodesktop}\AutoTrans"; Filename: "{app}\autoTrans.exe"; IconFilename: "{app}\icon\autotrans.ico"; Tasks: desktopicon

; Quick Launch (tùy chọn)
Name: "{userappdata}\Microsoft\Internet Explorer\Quick Launch\AutoTrans"; Filename: "{app}\autoTrans.exe"; IconFilename: "{app}\icon\autotrans.ico"; Tasks: quicklaunchicon

[Registry]
; Khởi động cùng Windows (tùy chọn)
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "AutoTrans"; ValueData: "{app}\autoTrans.exe"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
; Launch application after installation
Filename: "{app}\autoTrans.exe"; Description: "Launch AutoTrans"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Delete log and config files when uninstalling
Type: filesandordirs; Name: "{app}\logs"
Type: filesandordirs; Name: "{app}\config"

[Code]
// Installation complete notification
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    MsgBox('AutoTrans has been installed successfully!' + #13#10 +
           'You can find the application in Start Menu or Desktop.', mbInformation, MB_OK);
  end;
end;
