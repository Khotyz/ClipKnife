#!/bin/sh
set -e
cd "$(dirname "$0")"
: "${WPF_DIR:?set WPF_DIR to the folder holding PresentationFramework.dll, PresentationCore.dll, WindowsBase.dll and System.Xaml.dll}"
mkdir -p dist
resources=$(sed -n 's|.*Include="\([^"]*\)"><LogicalName>\([^<]*\)</LogicalName>.*|-resource:\1,\2|p' src/Resources.props | tr '\\' '/')
[ -n "$resources" ] || { echo "No resources found in src/Resources.props" >&2; exit 1; }
mcs -nologo -langversion:5 -sdk:4.5 -target:winexe -optimize+ -codepage:utf8 -out:dist/ClipKnife.exe \
  -win32icon:assets/logo.ico $resources \
  -r:"$WPF_DIR/PresentationFramework.dll" -r:"$WPF_DIR/PresentationCore.dll" -r:"$WPF_DIR/WindowsBase.dll" -r:"$WPF_DIR/System.Xaml.dll" \
  -r:System.Web.Extensions.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll src/Core/*.cs src/App/*.cs
mcs -nologo -langversion:5 -sdk:4.5 -target:exe -optimize+ -codepage:utf8 -out:dist/ClipKnife.Cli.exe -win32icon:assets/logo.ico \
  -r:System.Web.Extensions.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll src/Core/*.cs src/Cli/Program.cs
echo "Built dist/ClipKnife.exe and dist/ClipKnife.Cli.exe"
