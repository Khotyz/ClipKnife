<p align="center"><img src="assets/logo.png" width="112" alt="ClipKnife logo"></p>
<h1 align="center">ClipKnife</h1>
<p align="center">A small, portable video toolkit for Windows with GPU encoding (AMD and NVIDIA) and a software fallback.<br>English and Brazilian Portuguese.</p>

## Features

| Tool | What it does |
|---|---|
| Caption studio | Player with speed, frame stepping and fullscreen, SRT/VTT/TXT transcript import, 23 animated presets, any font, trim, crop, export up to 4K |
| Compress | Fits a video under a size limit. Presets: Discord 10 / 20 MB, Email 25 MB, Steam chat 30 MB, Nitro Basic 50 MB, WhatsApp 180 MB, Nitro 500 MB |
| Vertical 9:16 | Blurred or black background, zoom, offsets, frame preview, 10 s sample |
| Trim | Instant lossless cut or frame-accurate re-encode |
| Crop | Draw the area to keep over the video (free or 16:9, 9:16, 1:1, 4:3, 4:5), drag edges to resize, type exact pixels |
| GIF | Palette-optimized GIFs |
| Extract audio | MP3, M4A, WAV, FLAC, Opus or AAC, optional loudness normalization |
| Convert | Remux to MP4/MKV/MOV, or re-encode with resolution and frame rate caps |
| Adjust | Speed, fade in and out, rotation, mirror, mute, loudness |
| Merge | Joins videos of different sizes and frame rates, to MP4 or MKV |

Platform limits change from time to time; you can always type a custom size. Compress can also write MP4 or MKV.

Also included:

- **Media details:** container, duration, bitrate and a table of every stream
- **Job history:** the last 50 jobs, with Redo and Show in folder
- **Batch queue:** line up jobs with **Queue**, reorder them and run them one after another
- **My presets:** save the options of any tool under a name
- **Trim thumbnails:** click a frame to set the start, right-click to set the end
- **Time left** next to the progress percentage
- **Explorer menu (optional):** Compress, Convert, Crop and Extract audio on the right-click menu of files, each one can be turned on or off

History is stored in `clipknife.history.json` and presets in `clipknife.presets.json`, next to `ClipKnife.ini`.

## Windows 11 menu

Without any extra step the options appear under **Show more options**. To place them in the main Windows 11
menu (a single **ClipKnife** entry that opens the options), open **Explorer menu…** and choose **Add to Windows 11 main menu**. Windows asks for administrator
permission once, because the menu component is installed as an unsigned package
([`Add-AppxPackage -AllowUnsigned`](https://learn.microsoft.com/windows/msix/package/unsigned-package)).
No certificate is added to your system. Its files are kept in `%LocalAppData%\ClipKnife\shell`, and
**Remove from Windows 11 main menu** or the uninstaller takes it out.

## Keyboard shortcuts

| Keys | Action |
|---|---|
| Ctrl+O | Open a file |
| Ctrl+S | Choose where to save |
| Enter | Start (when not typing in a text box) |
| Esc | Cancel the running job |
| Ctrl+1 … Ctrl+9 | Switch tool |
| Ctrl+H / Ctrl+D / Ctrl+Q | History / Details / Queue |

## Command line

`ClipKnife.Cli.exe` runs the same tools without the window. It is produced by `build.bat` and by the solution.

```bat
ClipKnife.Cli compress -i "my video.mp4" --max-size 20 --codec hevc
ClipKnife.Cli crop -i clip.mp4 --aspect 1:1
ClipKnife.Cli crop -i clip.mp4 --x 100 --y 0 --width 800 --height 720
ClipKnife.Cli vertical -i clip.mp4 -o short.mp4 --zoom 1.35 --blur 25
ClipKnife.Cli adjust -i clip.mp4 --speed 1.5 --fade-in 1 --fade-out 2
ClipKnife.Cli audio -i clip.mp4 --format opus --normalize
ClipKnife.Cli merge -i a.mp4 -i b.mp4 -o joined.mkv
ClipKnife.Cli compress -i clip.mp4 --preset "My preset"
ClipKnife.Cli probe -i clip.mp4
```

Run `ClipKnife.Cli help` for every option. Progress goes to stderr. Exit codes: `0` ok, `1` bad arguments,
`2` FFmpeg failed, `3` cancelled. `--encoder auto|amd|nvidia|software` chooses the encoder (default: the one saved in the app, else `auto`); `--software` is a shortcut for the software encoders.
An output given with `-o` is overwritten; without `-o` a new name is chosen next to the input.
The command line does not download FFmpeg: it uses the one ClipKnife downloaded, or one on `PATH`.

## Requirements

- Windows 10 or 11, 64-bit, with .NET Framework 4.8 (preinstalled on current versions)
- A GPU with hardware encoding is recommended: AMD (AMF) or NVIDIA (NVENC), with an up-to-date driver. AV1 appears only on GPUs that support it. Without one, ClipKnife uses the software encoders (x264, x265, SVT-AV1 or libaom), which are slower
- FFmpeg: an existing installation is used, otherwise ClipKnife downloads the GPL build (about 180 MB) automatically
- Microsoft Edge or another modern browser for the caption studio

## Use

From the [latest release](https://github.com/Khotyz/ClipKnife/releases/latest), either run `ClipKnife-Portable.exe` or install with `ClipKnife-Setup.exe`.
If something is missing (.NET Framework 4.8 in the installer; FFmpeg or the GPU driver in the app), you are asked whether to get it now.
FFmpeg and settings are stored next to the executable when that folder is writable,
otherwise in `%LOCALAPPDATA%\ClipKnife`.
The executable is not code-signed, so Windows SmartScreen may warn on first run.

## Encoders

ClipKnife tests the encoders your FFmpeg offers when it starts and uses the best one for each codec:

| Order in Auto | Encoder |
|---|---|
| 1 | NVIDIA NVENC (H.264, HEVC, AV1) |
| 2 | AMD AMF (H.264, HEVC, AV1) |
| 3 | Software: x264, x265, SVT-AV1 or libaom |

If the chosen vendor has no working encoder for a codec, that codec falls back to the next one, so an NVIDIA or AMD
card never blocks a codec it cannot do. Pick a vendor in the sidebar under the encoder status, or with `--encoder` on the command line.
Compress aims for 97% of the size limit and makes a second pass if the first lands under 93%.

## Caption studio

1. Load a video, open **Caption studio** and click **Open caption studio**.
2. Import an SRT, VTT or TXT transcript, or paste one. A `.srt` with the same name as the video is loaded automatically.
3. Edit text and timing, add captions or free text, drag them on the video, pick a preset and a font.
4. Set the trim points, format (9:16, 4:5, 1:1, 16:9, original), crop and output resolution, then **Export video**.

The studio is laid out in three columns: the video with its player, the caption list, and a side panel with Style, Font, Frame and Export tabs. Every control has a tooltip, and the **?** button (or the `?` key) lists the shortcuts.

**Player:** speed 0.25x to 2x, frame stepping, previous and next caption, volume, trim loop, fullscreen and caption markers on the timeline.

| Keys | Action |
|---|---|
| Space, K | Play or pause |
| J, L | Back or forward 5 s |
| Left, Right | One frame (Shift: 1 s) |
| [ and ] | Previous or next caption |
| N | New caption |
| M, F | Mute, fullscreen |
| G | Turn dragging captions on the video on or off |
| ? | List of shortcuts |

**Fonts:** choose any font installed on the PC, one of the most used free fonts, or add a TTF, OTF, WOFF or WOFF2 file.
The suggestions are ranked by popularity on Google Fonts and the font files come from the free [Fontsource](https://fontsource.org) API
(open-source licenses). A font is downloaded only when you scroll to it or choose it, then cached in `%LocalAppData%\ClipKnife\fonts`.
Without internet the built-in list of caption fonts is shown and installed fonts still work.

**Transcripts:** TXT files and pasted text accept `[00:01:02.500 --> 00:01:05.000] text`, `00:12 text`, `Speaker 1 (00:12): text`,
a speaker line ending in a time followed by the text, SRT and VTT. Lines with only a start time end at the next start or when the reading time is over,
and long passages are split into short captions. Text without any times is spread across the trim by length.

**Export:** the panel shows the exact resolution, label (720p, 1080p, 1440p, 4K), fps, number of frames, duration and number of captions before you start.
The file name includes the resolution (`video_captioned_1080p.mp4`) and, when it finishes, the output is measured again and its
real resolution, frame count, duration and size are shown.

Word-by-word timing is estimated from each caption's duration and word length, because SRT files
have no per-word times. Short captions give the best sync. The project is saved beside the video as
`<video>.clipknife.json`.

The studio is a local page served only on `localhost`, protected by a random token. The page draws
each caption frame with the same JavaScript used by the preview and FFmpeg composites those frames,
so the result matches what you see. Export speed depends mostly on frame count; keep the window open.

## Build

**Visual Studio 2022:** install the *.NET desktop development* workload, open `ClipKnife.sln` and press F5.
The project is C#.

**Without Visual Studio:** run `build.bat`. It uses the C# compiler that ships with Windows; no SDK or packages. The Windows 11 menu
component is the one exception: it is compiled only when the Visual Studio *Desktop development with C++*
workload and a Windows SDK are installed (official releases include it); everything else builds without them.
The results are `dist\ClipKnife.exe` and `dist\ClipKnife.Cli.exe`.

## Releases and auto-update

1. Raise `Version` in `src/Core/BuildInfo.cs` and rewrite `CHANGELOG.md` with the changes of that version only (the file does not accumulate; each release replaces it).
2. Push to `main`.
3. The `Release` workflow checks that the version has no release yet, runs the tests, builds, and when everything succeeds creates the tag and the release with
   `ClipKnife-Portable.exe` and `ClipKnife-Setup.exe`. The release description is `CHANGELOG.md` plus a link comparing it with the previous release.

A push whose version already has a release does nothing, and an empty changelog stops the workflow before building.

Release builds know their repository and version. On start they check the latest release and, if it
is newer, ask whether to install it. Nothing is downloaded without your consent; if you say no, an **Update** button stays in the sidebar. The download is verified against the SHA-256 digest published by GitHub before the
executable is replaced. The repository must be **public**. Local builds use the version written in `src/Core/BuildInfo.cs`.
To turn checks off, add `auto_update=0` to `ClipKnife.ini`.

## Tests

On Linux with Mono and FFmpeg:

```sh
sh tests/run.sh              # core tools and command line, with software encoders
python3 tests/studio_test.py # caption studio end to end (needs Playwright)
```

AMD and NVIDIA hardware encoding cannot be covered by these tests and has to be checked on a machine with that GPU.

## Project layout

```
src/Core   FFmpeg commands, jobs, encoders, fonts, download, updater, studio server (no UI code)
src/App    WPF window
src/Cli    Command line
src/Shell  Windows 11 menu component (C++) and package manifest
src/Web    Caption studio (HTML, CSS, JavaScript). Presets live in presets.js
tests      Automated tests
CHANGELOG.md   Changes of the current version; becomes the release description
assets     Logo
```

## License

ClipKnife is released under the [GNU General Public License v3.0](LICENSE). See [THIRD-PARTY.md](THIRD-PARTY.md) about FFmpeg.
