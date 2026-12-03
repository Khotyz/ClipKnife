; Inno Setup script. Built by the release workflow after dist\ClipKnife.exe exists.
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

[Setup]
AppId={{B3E5A1C7-2D94-4F6B-8A0E-5C71D2F9E643}
AppName=ClipKnife
AppVersion={#AppVersion}
AppPublisher=Khotyz
AppPublisherURL=https://github.com/Khotyz/ClipKnife
; Per-user install: no administrator prompt, and the app can update itself.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\ClipKnife
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
LicenseFile=..\LICENSE
SetupIconFile=..\assets\logo.ico
UninstallDisplayIcon={app}\ClipKnife.exe
OutputDir=..\dist
OutputBaseFilename=ClipKnife-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
en.NetMissing=Missing: .NET Framework 4.8.%n%nOpen the download page now? Run this setup again after installing it.
ptbr.NetMissing=Está faltando: .NET Framework 4.8.%n%nDeseja baixar agora? Depois de instalar, abra este instalador novamente.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\dist\ClipKnife.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"
Source: "..\THIRD-PARTY.md"; DestDir: "{app}"

[Icons]
Name: "{autoprograms}\ClipKnife"; Filename: "{app}\ClipKnife.exe"
Name: "{autodesktop}\ClipKnife"; Filename: "{app}\ClipKnife.exe"; Tasks: desktopicon

[Run]
; On first start the app offers to download FFmpeg and checks the AMD encoder.
Filename: "{app}\ClipKnife.exe"; Description: "{cm:LaunchProgram,ClipKnife}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\ffmpeg"
Type: files; Name: "{app}\ClipKnife.ini"
Type: files; Name: "{app}\ClipKnife.exe.old"

[Code]
function InitializeSetup(): Boolean;
var
  Release: Cardinal;
  ErrorCode: Integer;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
  if not Result then
    if SuppressibleMsgBox(CustomMessage('NetMissing'), mbConfirmation, MB_YESNO, IDNO) = IDYES then
      ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet-framework/net48', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
end;
