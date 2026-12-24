# Privacy Policy

_Last updated: December 2026_

ClipKnife is an offline-first desktop application. It has no accounts, no analytics and no telemetry. **Your videos never leave your computer.**

## What ClipKnife processes

- The videos, audio and subtitle files you open. They are processed locally by FFmpeg.
- Your settings, such as language, theme, encoder and folders.

## What is stored on your computer

| Data | Location | Purpose |
| ---- | -------- | ------- |
| Settings | `ClipKnife.ini` next to the app, or in `%LocalAppData%\ClipKnife` when that folder is read-only | Remember your preferences |
| Logs | `%LocalAppData%\ClipKnife\logs` (rotated, small) | Help you diagnose problems |
| History and encoder cache | `%LocalAppData%\ClipKnife` | Recent jobs and detected encoders |
| FFmpeg | `%LocalAppData%\ClipKnife` | Downloaded once, after you agree |
| Caption projects | Next to the video as `<video>.clipknife.json` and a `.bak` backup | Save your caption work |
| Preview copies | Your temporary folder | Smooth playback of large videos; removed when you close the tool |

Log files can contain file names and FFmpeg commands. Your Windows user name is removed from anything ClipKnife prepares for a bug report.

## Network connections

ClipKnife connects to the internet only in the cases below.

| When | Where | What is sent |
| ---- | ----- | ------------ |
| Checking for updates (can be turned off in Settings) | `api.github.com`, then the release download on `github.com` | A standard HTTPS request. No personal data |
| Installing FFmpeg, after you confirm | `github.com` (GyanD/codexffmpeg), with `gyan.dev` as a mirror | A standard download request |
| Choosing a caption font in the studio | `fonts.google.com` and `api.fontsource.org` | A request for the font list or the selected font |
| Installing .NET Framework 4.8, only if the installer needs it | `microsoft.com` | A standard download request |

Like any web request, these reveal your IP address to the server that answers them. ClipKnife sends nothing else and has no servers of its own.

## Reporting a problem

The **Report issue** button opens a prefilled GitHub issue in your browser. Nothing is sent until you review it and press submit on GitHub. GitHub's own [privacy statement](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement) applies to anything you post there.

## The caption studio

The studio runs as a local web page served only on `127.0.0.1`. It is protected by a per-session token and is not reachable from other computers.

## Your control

- Turn off update checks in **Settings**.
- Decline the FFmpeg download and point ClipKnife at your own FFmpeg instead.
- Delete the `%LocalAppData%\ClipKnife` folder to remove logs, history and downloaded tools.

## Children

ClipKnife does not collect data from anyone, including children.

## Changes

If this policy changes, the update will appear in this file and in the release notes.

## Contact

Open a [discussion or issue](https://github.com/Khotyz/ClipKnife/issues) for privacy questions. For a security problem, follow the [Security Policy](SECURITY.md).
