# Third-party software

## FFmpeg

ClipKnife does **not** include or link FFmpeg. It runs `ffmpeg.exe` and `ffprobe.exe` as separate programs.
When they are missing, the user may choose to download the **GPL** build (it includes the software encoders libx264 and libx265) published by
[BtbN/FFmpeg-Builds](https://github.com/BtbN/FFmpeg-Builds). Its license file and a `SOURCE.txt`
describing the exact package are saved next to the binaries.

FFmpeg is a trademark of Fabrice Bellard. ClipKnife is not affiliated with the FFmpeg project.
See <https://ffmpeg.org/legal.html>.

If you ever redistribute the FFmpeg binaries together with ClipKnife, you become a distributor of
FFmpeg and must follow its license, including providing the matching source code.

## Codec patents

H.264, HEVC and AAC may be covered by patents in some countries. This matters mostly for
commercial products; get legal advice before selling one.
