@echo off
setlocal
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
if not exist "%FW%\csc.exe" (
  echo csc.exe not found. .NET Framework 4.8 is required.
  if not defined CI pause
  exit /b 1
)
if not exist dist mkdir dist
if exist build\shell rmdir /s /q build\shell
set SHELLRES=
powershell -NoProfile -ExecutionPolicy Bypass -File src\Shell\build-shell.ps1
if errorlevel 1 (
  if defined CI exit /b 1
  echo Windows 11 menu component skipped. It needs the C++ workload and a Windows SDK from Visual Studio.
) else (
  set SHELLRES=/resource:build\shell\ClipKnife.Shell.dll,ClipKnife.Shell.dll /resource:build\shell\ClipKnife.Shell.msix,ClipKnife.Shell.msix
)
"%FW%\csc.exe" /nologo /target:winexe /optimize+ /utf8output /codepage:65001 /out:dist\ClipKnife.exe ^
 /win32icon:assets\logo.ico ^
 /resource:src\App\MainWindow.xaml,MainWindow.xaml /resource:assets\logo.png,logo.png ^
 /resource:src\Web\index.html,index.html /resource:src\Web\studio.css,studio.css /resource:src\Web\studio.js,studio.js /resource:src\Web\presets.js,presets.js /resource:src\Web\lang.js,lang.js %SHELLRES% ^
 /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" ^
 /r:System.Xaml.dll /r:System.Xml.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
 src\Core\*.cs src\App\*.cs
if errorlevel 1 (
  if not defined CI pause
  exit /b 1
)
"%FW%\csc.exe" /nologo /target:exe /optimize+ /utf8output /codepage:65001 /out:dist\ClipKnife.Cli.exe ^
 /win32icon:assets\logo.ico ^
 /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
 src\Core\*.cs src\Cli\Program.cs
if errorlevel 1 (
  if not defined CI pause
  exit /b 1
)
echo Built dist\ClipKnife.exe and dist\ClipKnife.Cli.exe
