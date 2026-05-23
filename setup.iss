#define MyAppName "EID Link"
#define MyAppVersion "1.0"
#define MyAppPublisher "Abaci Technologies"
#define MyAppExeName "api.exe"
#define SourcePath "bin\Release\net8.0-windows\win-x64\publish"

[Setup]
AppId={{B8329E51-5066-4E3B-B5B9-6E356C1F7C32}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={commonpf}\EIDLink
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=Output
OutputBaseFilename=EIDLink_Setup
Compression=lzma
SolidCompression=yes
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=commandline dialog
LicenseFile=disclaimer.txt

[Files]
Source: "..\eidlink_electron_fork\release\win-unpacked\*"; DestDir: "{app}"; Flags: recursesubdirs
Source: "{#SourcePath}\*"; DestDir: "{app}\BackendProcess"; Flags: ignoreversion recursesubdirs createallsubdirs
; Source: "windowsdesktop-runtime-8.0.13-win-x64.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall
Source: "Abaci Logo.bmp"; Flags: dontcopy

[Run]
; Install .NET Runtime first
; Filename: "{tmp}\windowsdesktop-runtime-8.0.13-win-x64.exe"; Parameters: "/install /quiet /norestart"; StatusMsg: "Installing .NET Runtime..."; Flags: waituntilterminated

; Stop and remove existing service
; Filename: "sc.exe"; Parameters: "stop EIDLink"; Flags: runhidden; StatusMsg: "Stopping existing service..."; Check: ServiceExists
; Filename: "sc.exe"; Parameters: "delete EIDLink"; Flags: runhidden; StatusMsg: "Removing existing service..."; Check: ServiceExists

; Configure network and firewall with explicit admin permissions
Filename: "netsh.exe"; Parameters: "http add urlacl url=http://+:5050/ user=Everyone listen=yes"; Flags: runhidden
Filename: "netsh.exe"; Parameters: "advfirewall firewall add rule name=""EID Link Service"" dir=in action=allow program=""{app}\BackendProcess\api.exe"" enable=yes profile=any"; Flags: runhidden
Filename: "netsh.exe"; Parameters: "advfirewall firewall add rule name=""EID Link Service"" dir=out action=allow program=""{app}\BackendProcess\api.exe"" enable=yes profile=any"; Flags: runhidden

; Create and configure service (removed duplicate create command)
; Filename: "sc.exe"; Parameters: "create EIDLink binPath= ""{app}\api.exe"" DisplayName= ""EID Link Service"" start= delayed-auto obj= LocalSystem type= own"; Flags: runhidden; StatusMsg: "Creating service..."
; Filename: "sc.exe"; Parameters: "sdset EIDLink D:(A;;CCLCSWRPWPDTLOCRRC;;;SY)(A;;CCDCLCSWRPWPDTLOCRSDRCWDWO;;;BA)(A;;CCLCSWLOCRRC;;;IU)(A;;CCLCSWLOCRRC;;;SU)"; Flags: runhidden
; Filename: "sc.exe"; Parameters: "description EIDLink ""EID Card Reader and API Service"""; Flags: runhidden
; Filename: "sc.exe"; Parameters: "config EIDLink type= own"; Flags: runhidden
; Filename: "sc.exe"; Parameters: "failure EIDLink reset= 0 actions= restart/30000/restart/30000/run/30000"; Flags: runhidden
; Simplified dependencies
; Filename: "sc.exe"; Parameters: "config EIDLink depend= HTTP/Tcpip"; Flags: runhidden

; Start the service with longer delay
; Filename: "cmd.exe"; Parameters: "/c timeout /t 15 /nobreak"; Flags: runhidden
; Filename: "sc.exe"; Parameters: "start EIDLink"; Flags: runhidden; StatusMsg: "Starting service..."

; Launch EIDLink Frontend
Filename: "{app}\EIDLink.exe"; Description: "Launch EID Link"; Flags: nowait postinstall skipifsilent

[Icons]
Name: "{group}\EID Link"; Filename: "{app}\EIDLink.exe"

; [Registry]
; Registry section can be empty for now
;Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "EID Link"; ValueData: """{app}\EIDLink.exe"""; Flags: uninsdeletevalue

[UninstallRun]
; Stop and remove service during uninstallation
; Filename: "sc.exe"; Parameters: "stop EIDLink"; Flags: runhidden; StatusMsg: "Stopping service..."; Check: ServiceExists
; Filename: "cmd.exe"; Parameters: "/c timeout /t 5 /nobreak"; Flags: runhidden; Check: ServiceExists
; Filename: "sc.exe"; Parameters: "delete EIDLink"; Flags: runhidden; StatusMsg: "Removing service..."; Check: ServiceExists
; Filename: "cmd.exe"; Parameters: "/c timeout /t 5 /nobreak"; Flags: runhidden; Check: ServiceExists

; Remove network configuration
Filename: "netsh.exe"; Parameters: "http delete urlacl url=http://+:5050/"; Flags: runhidden
Filename: "netsh.exe"; Parameters: "advfirewall firewall delete rule name=""EID Link Service"""; Flags: runhidden

; [Code]
// function ServiceExists: Boolean;
// var
  // ResultCode: Integer;
// begin
  // Result := not Exec('sc.exe', 'query EIDLink', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) or (ResultCode = 0);
// end;

[Code]
var
  MyPage: TWizardPage;
  MyImage: TBitmapImage;
  MyLabel: TLabel;

procedure InitializeWizard;
begin
  WizardForm.InnerPage.Color := clWhite;
  WizardForm.Color := clWhite; 
  WizardForm.InnerPage.ParentBackground := False;
  WizardForm.InnerPage.Visible := False;
  
  ExtractTemporaryFile('Abaci Logo.bmp');

  MyPage := CreateCustomPage(wpWelcome, 'About EID Link', 'Easily scan Emirates ID cards and automatically use the data across your apps, forms, and services.');

  // Add image
  MyImage := TBitmapImage.Create(MyPage);
  MyImage.Parent := MyPage.Surface;
  
  MyImage.Bitmap.LoadFromFile(ExpandConstant('{tmp}\Abaci Logo.bmp'));
  MyImage.Left := 20;
  MyImage.Top := 20;
  MyImage.Width := 200;
  MyImage.Height := 100;
  MyImage.Stretch := True;

  // Add paragraph below image
  MyLabel := TLabel.Create(MyPage);
  MyLabel.Parent := MyPage.Surface;
  MyLabel.AutoSize := False;
  MyLabel.SetBounds(20, MyImage.Top + MyImage.Height + 20, 600, 200); // X, Y, Width, Height
  MyLabel.WordWrap := True;
  MyLabel.Caption :=
    'Welcome to the installer!' + #13#10 +
    'This software is intended for internal use only. Please read the terms and conditions carefully before continuing.';
end;