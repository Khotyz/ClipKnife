<p align="center"><img src="assets/logo.png" width="112" alt="ClipKnife logo"></p>
<h1 align="center">ClipKnife</h1>
<p align="center"><b>A small, portable video toolkit for Windows.</b><br>Compress, trim, crop, convert and caption videos. GPU encoding (AMD and NVIDIA) with a software fallback.</p>

<p align="center">
  <a href="https://github.com/Khotyz/ClipKnife/releases/latest"><img alt="Release" src="https://img.shields.io/github/v/release/Khotyz/ClipKnife?style=for-the-badge&color=ff7a45"></a>
  <a href="https://github.com/Khotyz/ClipKnife/releases"><img alt="Downloads" src="https://img.shields.io/github/downloads/Khotyz/ClipKnife/total?style=for-the-badge&color=ff7a45"></a>
  <a href="https://github.com/Khotyz/ClipKnife/actions/workflows/release.yml"><img alt="Build" src="https://img.shields.io/github/actions/workflow/status/Khotyz/ClipKnife/release.yml?style=for-the-badge&label=build"></a>
  <a href="LICENSE"><img alt="License" src="https://img.shields.io/github/license/Khotyz/ClipKnife?style=for-the-badge&color=blue"></a>
</p>
<p align="center">
  <img alt="Windows 10 and 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white">
  <img alt=".NET Framework 4.8" src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white">
  <img alt="FFmpeg" src="https://img.shields.io/badge/FFmpeg-powered-007808?logo=ffmpeg&logoColor=white">
  <img alt="NVIDIA NVENC" src="https://img.shields.io/badge/NVIDIA-NVENC-76B900?logo=nvidia&logoColor=white">
  <img alt="AMD AMF" src="https://img.shields.io/badge/AMD-AMF-ED1C24?logo=amd&logoColor=white">
  <img alt="Languages" src="https://img.shields.io/badge/languages-8-informational">
</p>

<p align="center">
  <a href="https://github.com/Khotyz/ClipKnife/releases/latest"><b>Download</b></a> &middot;
  <a href="#features">Features</a> &middot;
  <a href="#caption-studio">Caption studio</a> &middot;
  <a href="#command-line">Command line</a> &middot;
  <a href="#build">Build</a>
</p>

<p align="center"><img src="docs/screenshots/studio.png" alt="Caption studio" width="900"></p>

## Download

Get the [latest release](https://github.com/Khotyz/ClipKnife/releases/latest) and pick one:

| File | For |
|---|---|
| `ClipKnife-Portable.exe` | Run from any folder, nothing to install |
| `ClipKnife-Setup.exe` | Installer with Start menu entry and uninstaller |

On first start ClipKnife downloads FFmpeg by itself if it is not installed. The executable is not code-signed, so Windows SmartScreen may warn on first run.

## Screenshots

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/trim.png" alt="Trim with player and timeline"><br><sub><b>Trim</b>: player, thumbnail timeline and draggable handles</sub></td>
    <td width="50%"><img src="docs/screenshots/compress.png" alt="Compress with platform buttons"><br><sub><b>Compress</b>: fit a video under a size limit, one click per platform</sub></td>
  </tr>
</table>

## Features

| Tool | What it does |
|---|---|
| Caption studio | Player, SRT/VTT/TXT transcript import, 27 animated presets, outline, shadow and background options, drag captions on the video with anchor points, any font, extra effects (shake, misalignment, float), trim, crop, export up to 4K |
| Compress | Fits a video under a size limit. One-click platforms (H.264, web-optimized MP4): Discord 10 / 20 MB, Email 25 MB, Steam chat 30 MB, Nitro Basic 50 MB, WhatsApp 180 MB, Nitro 500 MB |
| Vertical 9:16 | Blurred or black background, zoom, offsets, frame preview, 10 s sample |
| Trim | Built-in player and timeline with draggable handles and frame preview. Instant lossless cut or frame-accurate re-encode. **Save frame** exports the current frame as a full-size PNG or JPG |
| Crop | Draw the area to keep over the video (free or 16:9, 9:16, 1:1, 4:3, 4:5), drag edges to resize, type exact pixels |
| GIF | Palette-optimized GIFs |
| Extract audio | MP3, M4A, WAV, FLAC, Opus or AAC, optional loudness normalization and background noise reduction |
| Convert | Remux to MP4/MKV/MOV, or re-encode with resolution and frame rate caps |
| Adjust | Speed, fade in and out, rotation, mirror, mute, loudness normalization, background noise reduction and removal of silent parts |
| Merge | Joins videos of different sizes and frame rates, to MP4 or MKV |

Platform limits change from time to time; you can always type a custom size. Compress can also write MP4 or MKV.

Also included:

- **Light, dark or system theme** in the app and in the caption studio, chosen in Settings (and the studio header).
- **Settings flyout:** encoder, FFmpeg status, Explorer menu, language and update checks in one place, with a status dot in the sidebar
- **Media details:** container, duration, bitrate and a table of every stream
- **Job history:** the last 50 jobs, with Redo and Show in folder
- **Batch queue:** line up jobs with **Queue**, reorder them and run them one after another. Drop a folder, or several files, on Compress, Vertical, GIF, Extract audio, Convert or Adjust to queue every video in it with the current options (subfolders are not included)
- **Finish alert:** the taskbar icon flashes and a sound plays when a job or the whole queue finishes while ClipKnife is in the background (can be turned off in Settings). **Show in folder** appears next to the result
- **My presets:** save the options of a tool under a name (shown only on the tools where it makes sense)
- **8 languages:** English, Portuguese (Brazil), Spanish, Simplified Chinese, French, German, Russian and Japanese. The app picks your Windows language and you can change it in Settings
- **Tooltips** on every control
- **Time left** next to the progress percentage
- **Explorer menu (optional):** Compress, Convert, Crop and Extract audio on the right-click menu of video and audio files (not shortcuts or other files), each one can be turned on or off. ClipKnife detects it and never asks twice

History is stored in `clipknife.history.json` and presets in `clipknife.presets.json`, next to `ClipKnife.ini`.

## Windows 11 menu

Without any extra step the options appear under **Show more options**. To place them in the main Windows 11
menu (a single **ClipKnife** entry that opens the options), open **Explorer menu…** and choose **Add to Windows 11 main menu**. Windows asks for administrator
permission once, because the menu component is installed as an unsigned package
([`Add-AppxPackage -AllowUnsigned`](https://learn.microsoft.com/windows/msix/package/unsigned-package)).
No certificate is added to your system. Its files are kept in `%LocalAppData%\ClipKnife\shell`, and
**Remove from Windows 11 main menu** or the uninstaller takes it out.

## Keyboard shortcuts

Main window:

| Keys | Action |
|---|---|
| Ctrl+O | Open a file |
| Ctrl+S | Choose where to save |
| Enter | Start (when not typing in a text box) |
| Esc | Cancel the running job |
| Ctrl+1 … Ctrl+9 | Switch tool |
| Ctrl+H / Ctrl+D / Ctrl+Q | History / Details / Queue |
| Space, Left, Right, I, O | In Trim: play, step a frame (Shift: 1 s), set start, set end |

## Command line

`ClipKnife.Cli.exe` runs the same tools without the window. It is produced by `build.bat` and by the solution.

```bat
ClipKnife.Cli compress -i "my video.mp4" --max-size 20 --codec hevc
ClipKnife.Cli crop -i clip.mp4 --aspect 1:1
ClipKnife.Cli crop -i clip.mp4 --x 100 --y 0 --width 800 --height 720
ClipKnife.Cli vertical -i clip.mp4 -o short.mp4 --zoom 1.35 --blur 25
ClipKnife.Cli adjust -i clip.mp4 --speed 1.5 --fade-in 1 --fade-out 2
ClipKnife.Cli audio -i clip.mp4 --format opus --normalize --denoise
ClipKnife.Cli adjust -i talk.mp4 --remove-silence --denoise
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

## Where files go

FFmpeg and settings are stored next to the executable when that folder is writable, otherwise in `%LOCALAPPDATA%\ClipKnife`.
If .NET Framework 4.8 is missing (already included in current Windows 10 and 11), the installer downloads and installs it after asking. The app downloads FFmpeg by itself, with a second mirror as fallback, or you can drop `ffmpeg.exe` and `ffprobe.exe` next to ClipKnife. The Explorer menu component is statically linked, so no Visual C++ runtime is needed. For hardware encoding keep your GPU driver up to date.

## Encoders

ClipKnife tests the encoders your FFmpeg offers when it starts and uses the best one for each codec:

| Order in Auto | Encoder |
|---|---|
| 1 | NVIDIA NVENC (H.264, HEVC, AV1) |
| 2 | AMD AMF (H.264, HEVC, AV1) |
| 3 | Software: x264, x265, SVT-AV1 or libaom |

If the chosen vendor has no working encoder for a codec, that codec falls back to the next one, so an NVIDIA or AMD
card never blocks a codec it cannot do. Pick a vendor in **Settings** (sidebar), or with `--encoder` on the command line.
Compress aims for 97% of the size limit and makes a second pass if the first lands under 93%.

## Caption studio

1. Load a video, open **Caption studio** and click **Open caption studio**.
2. Import an SRT, VTT or TXT transcript, or paste one. A `.srt` with the same name as the video is loaded automatically.
3. Edit text and timing, add captions or free text, drag them on the video, pick a preset and a font.
   Under **Style** you can also set the position with a 3x3 anchor grid, a custom outline color, a modern layered shadow (or hard drop and glow) and a box, rounded box or pill background behind the text.
   **Extra effects** stack on top of any preset: shake, misalignment (each word is nudged and tilted a little so nothing looks perfectly aligned) and float, applied to every word, only the active word or the whole caption.
4. Set the trim points, format (9:16, 4:5, 1:1, 16:9, original), crop and output resolution, then **Export video**.

The studio is laid out in three columns: the video with its player, the caption list, and a side panel with Style, Font, Frame and Export tabs. Every control has a tooltip, and the **?** button (or the `?` key) lists the shortcuts.

**Dragging:** drag a caption straight on the video. It snaps to anchor points and guide lines (hold Shift to move freely). With a caption selected the anchor buttons move only that caption; otherwise they move all of them.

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

**Big videos:** files over 300 MB, above 1080p, above 30 fps or with a very high bitrate get a lighter preview copy made automatically (with a progress notice), so seeking and playback stay smooth even in 4K. The export always uses your original file.

**Audio on export:** the Export tab can normalize the loudness, reduce steady background noise and remove silent parts (pauses longer than half a second). Silent parts are cut from video and audio together and every caption keeps its place in the speech.

**Undo:** `Ctrl+Z` undoes and `Ctrl+Y` (or `Ctrl+Shift+Z`) redoes edits to captions and style. The previous saved project is kept next to it as `<video>.clipknife.json.bak`.

**No subtitles yet? Generate them first.** ClipKnife styles and burns captions; it does not transcribe speech. If your video has no subtitle file, create one with a free tool that runs on your own PC, then bring it here:

| Tool | Notes |
|---|---|
| [auto-subs](https://github.com/tmoroney/auto-subs) | Free and open source, transcribes speech locally |
| [Buzz](https://github.com/chidiwilliams/buzz) | Free and open source, offline transcription with Whisper models |
| [Subtitle Edit](https://github.com/SubtitleEdit/subtitleedit) | Free and open source subtitle editor, can also transcribe with Whisper and is good for fixing timing |

Export an SRT or VTT file, save it next to the video with the same name (ClipKnife loads it automatically) or use **Import** in the studio, then fix the text and style the captions here.
Automatic transcripts always contain mistakes, so read them once before exporting. Check each tool's own license and privacy terms.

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
docs       Screenshots used in this file
```

## Community

- [Contributing guide](CONTRIBUTING.md)
- [Code of Conduct](CODE_OF_CONDUCT.md)
- [Security policy](SECURITY.md)
- [Privacy policy](PRIVACY.md)
- [Getting help](SUPPORT.md)

## License

ClipKnife is released under the [GNU General Public License v3.0](LICENSE). See [THIRD-PARTY.md](THIRD-PARTY.md) about FFmpeg.
