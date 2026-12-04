<p align="center"><img src="assets/logo.png" width="112" alt="ClipKnife logo"></p>
<h1 align="center">ClipKnife</h1>
<p align="center">A small, portable video toolkit for Windows with AMD GPU encoding.<br>English and Brazilian Portuguese.</p>

## Features

| Tool | What it does |
|---|---|
| Caption studio | Live player, SRT/VTT import and editing, free text, 10 animated presets, trim, crop, vertical export |
| Compress | Fits a video under a size limit. Presets: Discord 10 / 20 MB, Email 25 MB, Steam chat 30 MB, Nitro Basic 50 MB, WhatsApp 180 MB, Nitro 500 MB |
| Vertical 9:16 | Blurred or black background, zoom, offsets, frame preview, 10 s sample |
| Trim | Instant lossless cut or frame-accurate re-encode |
| GIF | Palette-optimized GIFs |
| Extract audio | MP3, M4A or WAV, optional loudness normalization |
| Convert | Remux to MP4/MKV/MOV, or re-encode with resolution and frame rate caps |
| Adjust | Speed, rotation, mirror, mute, loudness |
| Merge | Joins videos of different sizes and frame rates |

Platform limits change from time to time; you can always type a custom size.

## Requirements

- Windows 10 or 11, 64-bit, with .NET Framework 4.8 (preinstalled on current versions)
- An AMD GPU with an up-to-date driver (AV1 appears only on GPUs that support it)
- FFmpeg: an existing installation is used, otherwise ClipKnife offers to download it (about 180 MB)
- Microsoft Edge or another modern browser for the caption studio

## Use

From the [latest release](https://github.com/Khotyz/ClipKnife/releases/latest), either run `ClipKnife-Portable.exe` or install with `ClipKnife-Setup.exe`.
If something is missing (.NET Framework 4.8 in the installer; FFmpeg or the AMD driver in the app), you are asked whether to get it now.
FFmpeg and settings are stored next to the executable when that folder is writable,
otherwise in `%LOCALAPPDATA%\ClipKnife`.
The executable is not code-signed, so Windows SmartScreen may warn on first run.

## Caption studio

1. Load a video, open **Caption studio** and click **Open caption studio**.
2. Import an SRT. A file with the same name as the video is loaded automatically.
3. Edit text and timing, add captions or free text, drag them on the video, pick a preset.
4. Set the trim points, format (9:16, 4:5, 1:1, 16:9, original) and crop, then **Export video**.

Word-by-word timing is estimated from each caption's duration and word length, because SRT files
have no per-word times. Short captions give the best sync. The project is saved beside the video as
`<video>.clipknife.json`.

The studio is a local page served only on `localhost`, protected by a random token. The page draws
each caption frame with the same JavaScript used by the preview and FFmpeg composites those frames,
so the result matches what you see. Export speed depends mostly on frame count; keep the window open.

## Build

**Visual Studio 2022:** install the *.NET desktop development* workload, open `ClipKnife.sln` and press F5.
The project is C#.

**Without Visual Studio:** run `build.bat`. It uses the C# compiler that ships with Windows; no SDK or packages.
The result is `dist\ClipKnife.exe`.

## Releases and auto-update

1. Merge your changes into `main`.
2. Create a release with a tag such as `1.0.0` and publish it.
3. The `Release` workflow tests, builds and attaches `ClipKnife-Portable.exe` and `ClipKnife-Setup.exe`.

Release builds know their repository and version. On start they check the latest release and, if it
is newer, ask whether to install it. Nothing is downloaded without your consent; if you say no, an **Update** button stays in the sidebar. The download is verified against the SHA-256 digest published by GitHub before the
executable is replaced. The repository must be **public**. Local builds use the version written in `src/Core/BuildInfo.cs`; releases take it from the tag.
To turn checks off, add `auto_update=0` to `ClipKnife.ini`.

## Tests

On Linux with Mono and FFmpeg:

```sh
sh tests/run.sh              # core tools, with software encoders
python3 tests/studio_test.py # caption studio end to end (needs Playwright)
```

AMD hardware encoding cannot be covered by these tests and has to be checked on an AMD machine.

## Project layout

```
src/Core   FFmpeg commands, jobs, download, updater, studio server (no UI code)
src/App    WPF window
src/Web    Caption studio (HTML, CSS, JavaScript). Presets live in presets.js
tests      Automated tests
assets     Logo
```

## License

ClipKnife is released under the [GNU General Public License v3.0](LICENSE). See [THIRD-PARTY.md](THIRD-PARTY.md) about FFmpeg.

<p align="right"><sub>↳ Made with the help of AI</sub></p>
