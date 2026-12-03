#!/bin/sh
# Runs the core tests on Linux with Mono and a system FFmpeg.
set -e
cd "$(dirname "$0")/.."
out=$(mktemp -d)
mcs -nologo -langversion:5 -codepage:utf8 -out:"$out/tests.exe" -r:System.Web.Extensions.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll src/Core/*.cs tests/CoreTests.cs
mono "$out/tests.exe"
