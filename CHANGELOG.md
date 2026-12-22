## What's new

### Security
- FFmpeg is now downloaded as a pinned version (9.0.2) and checked against a built-in SHA-256, with a second mirror that must match the same hash.
- The caption studio server listens only on 127.0.0.1, checks the Host and Origin of every request, compares its session token in constant time, sends no CORS headers and serves a strict Content-Security-Policy.
- The updater now runs the downloaded version once (`--self-test`) before swapping it in, checks free disk space and restores the previous version automatically if the new one fails to start.

### Fixes and improvements
- Rotating log in `%LocalAppData%\ClipKnife\logs` with a **Show log** button next to the status line; errors that were silently ignored are now logged.
- FFmpeg errors keep the beginning of the message (where the cause is), show a hint for common problems and offer **Report issue** or **Copy details** with your user name removed from paths.
- Before the FFmpeg download you can install it, point to an existing copy, or use the one from PATH.
- Encoder detection is cached (per FFmpeg file and encoder choice) so the app starts faster.
- Trim and crop previews are much faster on heavy videos: scrubbing and thumbnails read only keyframes, the exact frame appears when you stop, and the preview proxy is lighter (30 fps cap, hardware decoding when available, low priority).
- Trim player: big or heavy files (over 300 MB, above 1080p, above 30 fps or a very high bitrate) now use a light preview copy, seeks while dragging are throttled, and the clock ignores stale positions right after a seek. This fixes the black screen and the jump to the end when scrubbing a long video.
- Caption studio: dragging the seek bar on a long or heavy video no longer floods the player with seeks (one at a time, the last position wins), and the bar no longer snaps back while you drag it.
- Caption studio: undo and redo (`Ctrl+Z`, `Ctrl+Y`) and a `.bak` copy of the previous project.
- Fixed the crop boxes being read with a bitwise AND, and the lang.js file missing from the Visual Studio project.
- Settings are typed and migrated transparently; texts can be injected through `IStringProvider`.
- Builds: one shared resource list for build.bat, build.sh and the project file, and the shell component is required in Release builds. Releases verify the built version and run the core tests on Windows.
- README: suggested workflow with auto-subs for generating subtitles.
