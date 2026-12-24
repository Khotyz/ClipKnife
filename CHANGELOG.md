## What's new

- Caption studio: big or heavy videos (over 300 MB, above 1080p, above 30 fps or a very high bitrate) now get a lighter preview copy made automatically, with a progress notice. The notice sits over the video with progress and time left, and the player controls wait until it is ready, so the heavy original is never scrubbed while it cannot keep up. Seeking, scrubbing and playback stay smooth even in 4K, and the export always uses your original file. You can skip the copy at any time.
- Caption studio: dragging the seek bar sends one seek at a time and no longer snaps back while you drag, which fixes the black screen and the jump to the end.
- Trim: the preview copy is now shared with the studio, uses hardware decoding when available and runs at low priority; seeks while dragging are throttled and the clock ignores stale positions.
- Videos that the browser cannot play are handled by the same preview copy, with progress instead of a frozen screen.
- Temporary preview folders are now removed even when the player still holds the file for a moment, and cancelled preview copies no longer show up as errors in the log.
- New light theme, plus a "Follow system" option, for both the app and the caption studio. Choose it in Settings; the studio has a theme button in its header.
- The preview copy keeps good quality for vertical videos and the notice says why it is being built (resolution, frame rate and size).
- The studio now writes player problems to the log, so a report includes what the video player saw.
- "Report issue" opens the new bug report form with the version and error already filled in.
- Added SECURITY.md, PRIVACY.md, CONTRIBUTING.md, CODE_OF_CONDUCT.md, SUPPORT.md, issue forms and a pull request template.
- README: new guide for videos without subtitles, listing free tools that generate an SRT or VTT file to import into the studio.
- Finish alert: the taskbar icon flashes and a sound plays when a job or the whole queue finishes while ClipKnife is in the background. It can be turned off in Settings.
- Batch queue: drop a folder, or several files, on Compress, Vertical, GIF, Extract audio, Convert or Adjust to add every file to the queue with the current options.
- Trim: new Save frame button exports the frame under the playhead as a full-size PNG or JPG.
- Adjust: new Remove silent parts option cuts every pause longer than half a second and keeps audio and video in sync, and works together with speed, fades and the other options.
- Adjust and Extract audio: new Reduce background noise option, next to the existing loudness normalization.
- Caption studio: the Export tab now has Normalize loudness, Reduce background noise and Remove silent parts. Silent parts are cut from the video and the audio together, and the captions stay in sync with the speech.
