$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..\..')
$out = 'build\shell'
try {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (-not (Test-Path $vswhere)) { throw 'Visual Studio was not found' }
    $studio = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
    if (-not $studio) { throw 'The Visual Studio C++ tools were not found' }
    $makeappx = Get-ChildItem (Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin\10.*\x64\makeappx.exe') -ErrorAction SilentlyContinue |
        Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1
    if (-not $makeappx) { throw 'makeappx.exe from the Windows SDK was not found' }

    New-Item -ItemType Directory -Force "$out\package" | Out-Null
    $script = @(
        '@echo off',
        ('call "{0}\VC\Auxiliary\Build\vcvars64.bat" >nul' -f $studio),
        'cl /nologo /LD /O2 /MT /EHsc /utf-8 /DUNICODE /D_UNICODE /Fobuild\shell\ src\Shell\ClipKnifeShell.cpp /link /DEF:src\Shell\ClipKnifeShell.def /OUT:build\shell\ClipKnife.Shell.dll /IMPLIB:build\shell\ClipKnife.Shell.lib ole32.lib shell32.lib shlwapi.lib advapi32.lib user32.lib'
    )
    Set-Content -Path "$out\compile.cmd" -Value $script -Encoding Default
    & cmd.exe /d /c "$out\compile.cmd"
    if ($LASTEXITCODE -ne 0) { throw 'The C++ compiler failed' }

    Copy-Item src\Shell\AppxManifest.xml "$out\package\AppxManifest.xml" -Force
    Copy-Item assets\logo.png "$out\package\logo.png" -Force
    & $makeappx.FullName pack /o /nv /d "$out\package" /p "$out\ClipKnife.Shell.msix" | Out-Host
    if ($LASTEXITCODE -ne 0) { throw 'makeappx failed' }
}
catch {
    Remove-Item "$out\ClipKnife.Shell.msix", "$out\ClipKnife.Shell.dll" -ErrorAction SilentlyContinue
    Write-Host "Shell component: $_"
    exit 1
}
