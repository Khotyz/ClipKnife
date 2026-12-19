#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

[Setup]
AppId={{B3E5A1C7-2D94-4F6B-8A0E-5C71D2F9E643}
AppName=ClipKnife
AppVersion={#AppVersion}
AppPublisher=Khotyz
AppPublisherURL=https://github.com/Khotyz/ClipKnife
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
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"

[CustomMessages]
en.NetMissing=ClipKnife needs the Microsoft .NET Framework 4.8, which is not installed.%n%nDownload and install it now? (Windows will ask for permission.)
en.NetRestart=.NET Framework 4.8 was installed but Windows must restart before ClipKnife can run. Restart, then run this setup again.
en.NetFailed=The .NET Framework 4.8 could not be installed automatically. The download page will open. Install it and run this setup again.
ptbr.NetMissing=O ClipKnife precisa do Microsoft .NET Framework 4.8, que não está instalado.%n%nBaixar e instalar agora? (O Windows vai pedir permissão.)
ptbr.NetRestart=O .NET Framework 4.8 foi instalado, mas o Windows precisa reiniciar antes de usar o ClipKnife. Reinicie e abra este instalador novamente.
ptbr.NetFailed=Não foi possível instalar o .NET Framework 4.8 automaticamente. A página de download será aberta. Instale e abra este instalador novamente.
es.NetMissing=ClipKnife necesita Microsoft .NET Framework 4.8, que no está instalado.%n%n¿Descargarlo e instalarlo ahora? (Windows pedirá permiso.)
es.NetRestart=Se instaló .NET Framework 4.8, pero Windows debe reiniciarse antes de usar ClipKnife. Reinicie y vuelva a ejecutar este instalador.
es.NetFailed=No se pudo instalar .NET Framework 4.8 automáticamente. Se abrirá la página de descarga. Instálelo y vuelva a ejecutar este instalador.
fr.NetMissing=ClipKnife nécessite Microsoft .NET Framework 4.8, qui n'est pas installé.%n%nLe télécharger et l'installer maintenant ? (Windows demandera une autorisation.)
fr.NetRestart=.NET Framework 4.8 a été installé, mais Windows doit redémarrer avant d'utiliser ClipKnife. Redémarrez puis relancez cet installateur.
fr.NetFailed=Impossible d'installer .NET Framework 4.8 automatiquement. La page de téléchargement va s'ouvrir. Installez-le puis relancez cet installateur.
de.NetMissing=ClipKnife benötigt Microsoft .NET Framework 4.8, das nicht installiert ist.%n%nJetzt herunterladen und installieren? (Windows fragt nach der Berechtigung.)
de.NetRestart=.NET Framework 4.8 wurde installiert, aber Windows muss neu gestartet werden, bevor ClipKnife läuft. Starten Sie neu und führen Sie dieses Setup erneut aus.
de.NetFailed=.NET Framework 4.8 konnte nicht automatisch installiert werden. Die Downloadseite wird geöffnet. Installieren Sie es und führen Sie dieses Setup erneut aus.
ru.NetMissing=Для ClipKnife требуется Microsoft .NET Framework 4.8, который не установлен.%n%nСкачать и установить сейчас? (Windows запросит разрешение.)
ru.NetRestart=.NET Framework 4.8 установлен, но перед запуском ClipKnife нужно перезагрузить Windows. Перезагрузите компьютер и снова запустите эту программу установки.
ru.NetFailed=Не удалось автоматически установить .NET Framework 4.8. Откроется страница загрузки. Установите его и снова запустите эту программу установки.
ja.NetMissing=ClipKnife には Microsoft .NET Framework 4.8 が必要ですが、インストールされていません。%n%n今すぐダウンロードしてインストールしますか？（Windows が許可を求めます。）
ja.NetRestart=.NET Framework 4.8 をインストールしましたが、ClipKnife を使うには Windows の再起動が必要です。再起動してから、このセットアップをもう一度実行してください。
ja.NetFailed=.NET Framework 4.8 を自動的にインストールできませんでした。ダウンロードページを開きます。インストール後、このセットアップをもう一度実行してください。

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\dist\ClipKnife.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"
Source: "..\THIRD-PARTY.md"; DestDir: "{app}"

[Icons]
Name: "{autoprograms}\ClipKnife"; Filename: "{app}\ClipKnife.exe"
Name: "{autodesktop}\ClipKnife"; Filename: "{app}\ClipKnife.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Classes\*\shell\ClipKnife.Compress"; Flags: dontcreatekey uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\*\shell\ClipKnife.Convert"; Flags: dontcreatekey uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\*\shell\ClipKnife.Audio"; Flags: dontcreatekey uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\*\shell\ClipKnife.Crop"; Flags: dontcreatekey uninsdeletekey
Root: HKCU; Subkey: "Software\ClipKnife"; Flags: dontcreatekey uninsdeletekey

[UninstallRun]
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NonInteractive -Command ""Get-AppxPackage -Name Khotyz.ClipKnife.Shell | Remove-AppxPackage"""; Flags: runhidden; RunOnceId: "ShellPackage"

[Run]
Filename: "{app}\ClipKnife.exe"; Description: "{cm:LaunchProgram,ClipKnife}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{localappdata}\ClipKnife\shell"
Type: filesandordirs; Name: "{app}\ffmpeg"
Type: files; Name: "{app}\ClipKnife.ini"
Type: files; Name: "{app}\clipknife.history.json"
Type: files; Name: "{app}\clipknife.presets.json"
Type: files; Name: "{app}\ClipKnife.exe.old"

[Code]
const
  NetPage = 'https://dotnet.microsoft.com/download/dotnet-framework/net48';
  NetWeb = 'https://go.microsoft.com/fwlink/?linkid=2088631';

function NetInstalled(): Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
end;

function InstallNet(): Boolean;
var
  Code: Integer;
  Installer: String;
begin
  Result := False;
  try
    DownloadTemporaryFile(NetWeb, 'ndp48-web.exe', '', nil);
    Installer := ExpandConstant('{tmp}\ndp48-web.exe');
    if ShellExec('runas', Installer, '/passive /norestart', '', SW_SHOW, ewWaitUntilTerminated, Code) then
    begin
      if Code = 3010 then
        SuppressibleMsgBox(CustomMessage('NetRestart'), mbInformation, MB_OK, IDOK)
      else
        Result := NetInstalled();
    end;
  except
    Result := False;
  end;
end;

function InitializeSetup(): Boolean;
var
  ErrorCode: Integer;
begin
  Result := NetInstalled();
  if Result then Exit;
  if SuppressibleMsgBox(CustomMessage('NetMissing'), mbConfirmation, MB_YESNO, IDYES) <> IDYES then Exit;
  Result := InstallNet();
  if not Result and not NetInstalled() then
  begin
    SuppressibleMsgBox(CustomMessage('NetFailed'), mbInformation, MB_OK, IDOK);
    ShellExec('open', NetPage, '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
  end;
end;
