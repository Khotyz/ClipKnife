## What's new

### Caption studio
- Player: playback speed (0.25x to 2x), frame stepping, previous and next caption, volume and mute, loop toggle for the trim, fullscreen, caption markers on the timeline. Shortcuts: J / K / L, arrow keys (Shift = 1 s), [ and ], M, F.
- 13 new presets, 23 in total: Highlighter, Sunset Gradient, Hollow Outline, Retro 3D, Glitch, Bounce, Cinema, Comic Pop, Underline Sweep, Focus In, Spotlight, Soft Label and Fire.
- Font picker with a live preview for every font. Choose any font installed on the PC, one of the most used free fonts (ranked by Google Fonts popularity, downloaded from Fontsource on demand and cached), or add your own TTF, OTF, WOFF or WOFF2 file. New bold, letter case and outline controls.
- Transcript import: load a TXT file or paste text with timestamps (`[00:01:02.500 --> 00:01:05.000] text`, `00:12 text`, `Speaker 1 (00:12): text`, `Speaker 1  0:12` on its own line) or plain text, which is spread across the trim. SRT and VTT still work.
- Export: output resolution 720p, 1080p, 1440p or 4K. A summary before exporting shows the exact resolution, fps, frame count, duration and number of captions. A frame counter shows progress while exporting, the resolution is added to the file name (`video_captioned_1080p.mp4`) and the finished file is measured again to report its real resolution, frames, duration and size.

### Encoders
- NVIDIA NVENC for H.264, HEVC and AV1, next to AMD. When a codec has no working hardware encoder, ClipKnife falls back to software (x264, x265, SVT-AV1 or libaom) for that codec.
- Each encoder is tested when FFmpeg is found, and the sidebar shows which ones are in use. An encoder selector (Auto, AMD, NVIDIA, Software) is saved in the settings and `--encoder` does the same on the command line.
- The FFmpeg download now uses the GPL build, which includes the software encoders.

### Compress
- Results land closer to the size limit: the target is 97% of the limit and a second pass is made when the first one comes in under 93%.

### Translations
- All new text is available in English and Brazilian Portuguese.
