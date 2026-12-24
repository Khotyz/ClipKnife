#!/bin/sh
set -u
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
bin="$work/app dir"
data="$work/my files ção"
mkdir -p "$bin" "$data"
mcs -nologo -langversion:5 -codepage:utf8 -out:"$bin/ClipKnife.Cli.exe" -r:System.Web.Extensions.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll src/Core/*.cs src/Cli/Program.cs || exit 1
printf 'language=en\n' > "$bin/ClipKnife.ini"
failed=0
cli() { mono "$bin/ClipKnife.Cli.exe" "$@"; }
check() {
    name=$1
    shift
    if "$@"; then echo "PASS $name"; else echo "FAIL $name"; failed=$((failed + 1)); fi
}
exits() {
    want=$1
    shift
    cli "$@" >"$work/stdout" 2>"$work/stderr"
    got=$?
    [ "$got" -eq "$want" ] && return 0
    echo "     expected exit $want, got $got: $(tail -5 "$work/stderr")"
    return 1
}
field() { cli probe -i "$1" | python3 -c "import json,sys; m=json.load(sys.stdin); print($2)"; }
is() { [ "$(field "$1" "$2")" = "$3" ]; }

src="$data/my source.mp4"
other="$data/second clip.mp4"
ffmpeg -loglevel error -y -f lavfi -i testsrc2=s=640x360:r=30:d=6 -f lavfi -i sine=d=6 -c:v libx264 -preset ultrafast -c:a aac -shortest "$src" || exit 1
ffmpeg -loglevel error -y -f lavfi -i testsrc=s=320x240:r=25:d=2 -c:v libx264 -preset ultrafast "$other" || exit 1

check "version" exits 0 version
check "no arguments" exits 1
check "unknown command" exits 1 explode
check "unknown flag" exits 1 trim -i "$src" --zoom 2
check "missing value" exits 1 compress -i "$src" --max-size
check "missing input" exits 1 compress --max-size 1
check "input not found" exits 1 trim -i "$data/nope.mp4"
check "bad codec" exits 1 compress -i "$src" --max-size 1 --codec vp8 --software
check "bad number" exits 1 adjust -i "$src" --speed fast --software
echo "not a video" > "$data/broken.mp4"
check "unreadable input" exits 1 trim -i "$data/broken.mp4"
check "ffmpeg failure" exits 2 convert -i "$src" -o "$data/bad.webm" --software
check "probe json" is "$src" "len(m['streams'])" 2
check "probe codec" is "$src" "m['streams'][0]['codec']" h264

check "compress" exits 0 compress -i "$src" -o "$data/c.mp4" --max-size 1 --codec h264 --software
check "progress lines" grep -q '^100% Pass 1' "$work/stderr"
check "compress under limit" [ "$(wc -c < "$data/c.mp4")" -le 1048576 ]
check "compress mkv" exits 0 compress -i "$src" -o "$data/c.mkv" --max-size 1 --container mkv --software --quiet
check "quiet" [ ! -s "$work/stderr" ]
check "mkv container" is "$data/c.mkv" "'matroska' in m['container']" True
check "container mismatch" exits 1 compress -i "$src" -o "$data/x.mp4" --max-size 1 --container mkv --software
check "vertical" exits 0 vertical -i "$src" -o "$data/v.mp4" --zoom 1.2 --offset-x -10 --offset-y 5 --black --software --quiet
check "vertical size" is "$data/v.mp4" "(m['width'], m['height'])" "(1080, 1920)"
check "trim" exits 0 trim -i "$src" -o "$data/t.mp4" --start 0:01 --end 3 --precise --software --quiet
check "trim length" is "$data/t.mp4" "abs(m['duration']-2)<0.2" True
check "crop" exits 0 crop -i "$src" -o "$data/cr.mp4" --x 20 --y 10 --width 300 --height 200 --software --quiet
check "crop size" is "$data/cr.mp4" "(m['width'], m['height'])" "(300, 200)"
check "crop aspect" exits 0 crop -i "$src" -o "$data/cr2.mp4" --aspect 1:1 --software --quiet
check "crop aspect size" is "$data/cr2.mp4" "m['width'] == m['height']" True
check "crop needs area" exits 1 crop -i "$src" --software
check "crop outside" exits 1 crop -i "$src" --x 600 --width 300 --height 200 --software
check "gif" exits 0 gif -i "$src" -o "$data/g" --start 1 --end 2 --width 320 --software --quiet
check "gif written" is "$data/g.gif" "m['width']" 320
for f in mp3 m4a wav flac opus aac; do
    check "audio $f" exits 0 audio -i "$src" --format $f -o "$data/a.$f" --quiet
    check "audio $f readable" is "$data/a.$f" "m['hasAudio']" True
done
check "default output name" exits 0 audio -i "$src" --format flac --quiet
check "default output exists" [ -f "$data/my source_audio.flac" ]
check "convert" exits 0 convert -i "$src" --container mkv --quiet
check "convert remux" is "$data/my source_converted.mkv" "m['streams'][0]['codec']" h264
check "convert encode" exits 0 convert -i "$src" -o "$data/h.mkv" --codec hevc --max-res 240 --software --quiet
check "convert hevc" is "$data/h.mkv" "(m['streams'][0]['codec'], m['height'])" "('hevc', 240)"
check "adjust" exits 0 adjust -i "$src" -o "$data/ad.mp4" --speed 2 --rotate right --mirror --normalize --fade-in 0.5 --fade-out 1 --software --quiet
check "adjust result" is "$data/ad.mp4" "m['width']==360 and abs(m['duration']-3)<0.3" True
check "denoise and silence flags" exits 0 adjust -i "$src" -o "$data/dn.mp4" --denoise --remove-silence --software --quiet
check "fade only" exits 0 adjust -i "$src" -o "$data/fade.mp4" --fade-out 2 --software --quiet
luma() { ffmpeg -loglevel error -ss "$2" -i "$1" -frames:v 1 -vf scale=1:1,format=gray -f rawvideo - | od -An -tu1 | tr -d ' '; }
check "fade reaches black" [ "$(luma "$data/fade.mp4" 5.9)" -lt 30 ]
check "fade too long" exits 1 adjust -i "$src" --fade-in 60 --software
check "merge" exits 0 merge -i "$src" -i "$other" -o "$data/m.mkv" --software --quiet
check "merge result" is "$data/m.mkv" "'matroska' in m['container'] and abs(m['duration']-8)<0.4" True
check "merge needs two" exits 1 merge -i "$src" --software

cat > "$bin/clipknife.presets.json" <<'JSON'
{"Audio":{"Voice note":{"AuMp3":"0","AuOpus":"1","AuNorm":"1"}},"Compress":{"tiny":{"CmSize":"1","CmMB":"1","CmGB":"0","CmH264":"1","CmScale":"1","CmMkv":"1","CmMp4":"0"}}}
JSON
check "preset audio" exits 0 audio -i "$src" --preset "voice note" --quiet
check "preset output" [ -f "$data/my source_audio.opus" ]
check "flag beats preset" exits 0 audio -i "$src" --preset "Voice note" --format wav -o "$data/p.wav" --quiet
check "preset compress" exits 0 compress -i "$src" --preset tiny --software --quiet
check "preset container" [ -f "$data/my source_compressed.mkv" ]
check "unknown preset" exits 1 audio -i "$src" --preset nothing

long="$data/long.mp4"
ffmpeg -loglevel error -y -f lavfi -i testsrc2=s=1280x720:r=30:d=120 -c:v libx264 -preset ultrafast "$long" || exit 1
cancel() {
    python3 - "$bin/ClipKnife.Cli.exe" "$long" "$data/never.mp4" <<'PY'
import os, pty, select, sys, time
pid, fd = pty.fork()
if pid == 0:
    os.execvp('mono', ['mono', sys.argv[1], 'vertical', '-i', sys.argv[2], '-o', sys.argv[3], '--software'])
seen = b''
def read(seconds, until=None):
    global seen
    end = time.time() + seconds
    while time.time() < end:
        if until and until in seen:
            return
        if select.select([fd], [], [], 0.1)[0]:
            try:
                chunk = os.read(fd, 4096)
            except OSError:
                return
            if not chunk:
                return
            seen += chunk
read(30, b'%')
read(1)
os.write(fd, b'\x03')
read(30)
status = os.waitpid(pid, 0)[1]
sys.exit(0 if os.WIFEXITED(status) and os.WEXITSTATUS(status) == 3 else 1)
PY
}
check "cancel exits 3" cancel
check "cancel leaves nothing" [ ! -e "$data/never.mp4" ]
check "no temp folders" [ -z "$(find "$data" -name '.clipknife_*')" ]

if [ $failed -eq 0 ]; then echo "CLI: ALL PASSED"; else echo "CLI: $failed FAILED"; exit 1; fi
