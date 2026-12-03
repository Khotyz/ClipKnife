#!/bin/sh
# Cross-builds on Linux with Mono. WPF_DIR must contain the WPF reference assemblies (e.g. from wine-mono).
set -e
cd "$(dirname "$0")"
: "${WPF_DIR:?set WPF_DIR to the folder holding PresentationFramework.dll, PresentationCore.dll, WindowsBase.dll and System.Xaml.dll}"
mkdir -p dist
mcs -nologo -langversion:5 -sdk:4.5 -target:winexe -optimize+ -codepage:utf8 -out:dist/ClipKnife.exe \
  -win32icon:assets/logo.ico -resource:src/App/MainWindow.xaml,MainWindow.xaml -resource:assets/logo.png,logo.png \
 -resource:src/Web/index.html,index.html -resource:src/Web/studio.css,studio.css -resource:src/Web/studio.js,studio.js -resource:src/Web/presets.js,presets.js \
  -r:"$WPF_DIR/PresentationFramework.dll" -r:"$WPF_DIR/PresentationCore.dll" -r:"$WPF_DIR/WindowsBase.dll" -r:"$WPF_DIR/System.Xaml.dll" \
  -r:System.Web.Extensions.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll src/Core/*.cs src/App/*.cs
echo "Built dist/ClipKnife.exe"
