#!/bin/sh
set -u
cd "$(dirname "$0")/.."
failed=0
check() {
    name=$1
    shift
    if "$@"; then echo "PASS $name"; else echo "FAIL $name"; failed=$((failed + 1)); fi
}
listed() { sed -n 's|.*Include="\([^"]*\)"><LogicalName>.*|\1|p' src/Resources.props | tr '\\' '/'; }
all_exist() { for f in $(listed); do [ -f "$f" ] || { echo "missing $f" >&2; return 1; }; done; }
web_listed() { for f in src/Web/*; do listed | grep -qx "$f" || { echo "not listed: $f" >&2; return 1; }; done; }
names_unique() { [ "$(sed -n 's|.*<LogicalName>\([^<]*\)</LogicalName>.*|\1|p' src/Resources.props | sort | uniq -d | wc -l)" -eq 0 ]; }
check "resources exist" all_exist
check "every web file is embedded" web_listed
check "logical names are unique" names_unique
check "app project uses the shared list" grep -q 'src\\Resources.props' ClipKnife.csproj
check "app project has no private resource list" sh -c '! grep -q "<EmbeddedResource Include=\"src" ClipKnife.csproj'
check "build.sh uses the shared list" grep -q 'src/Resources.props' build.sh
check "build.bat uses the shared list" grep -q 'src\\resources.ps1' build.bat
check "shell failures are fatal in Release" grep -q 'ContinueOnError="$(ShellOptional)"' ClipKnife.csproj
check "Release makes the shell mandatory" grep -q '<ShellOptional>false</ShellOptional>' ClipKnife.csproj
check "cli project sources" grep -q 'src\\Cli\\Program.cs' ClipKnife.Cli.csproj
if [ "$failed" -ne 0 ]; then echo "$failed manifest check(s) failed"; exit 1; fi
echo "MANIFEST: ALL PASSED"
