# Security Policy

## Supported versions

Only the latest release receives security fixes. ClipKnife updates itself, so staying current is the supported way to stay protected.

| Version | Supported |
| ------- | --------- |
| Latest release | Yes |
| Older releases | No |

## Reporting a vulnerability

**Please do not open a public issue for a security problem.**

Use GitHub's private reporting instead:

1. Open the [Security tab](https://github.com/Khotyz/ClipKnife/security) of the repository.
2. Choose **Report a vulnerability**.
3. Describe the problem, the affected version and the steps to reproduce it.

You can expect an acknowledgement within 7 days. After that we will keep you updated while the issue is confirmed, fixed and released. Reporters are credited in the release notes unless they prefer to stay anonymous.

## Scope

In scope:

- The caption studio's local web server (token, Host and Origin checks, content security policy).
- The auto-updater and the FFmpeg downloader (download source, checksum verification, rollback).
- The Windows 11 context menu shell component and the installer.
- Anything that lets a crafted video, subtitle file or project file run code or write outside its intended location.

Out of scope:

- Vulnerabilities in FFmpeg itself. Please report them to the [FFmpeg project](https://ffmpeg.org/security.html).
- Attacks that require an attacker to already control the user's account or machine.
- Reports from automated scanners with no demonstrated impact.

## How ClipKnife protects you

- The studio server listens on `127.0.0.1` only and requires a random per-session token on every request.
- Requests with an unexpected `Host` or `Origin` header are rejected, and no CORS headers are sent.
- Pages are served with a strict content security policy and `X-Content-Type-Options: nosniff`.
- FFmpeg is downloaded only after you agree, from a pinned version, and its SHA-256 checksum is verified before it is used.
- Updates are downloaded over HTTPS, started once as a self-test, and rolled back automatically if the new version fails to start.
- ClipKnife collects no telemetry. See the [Privacy Policy](PRIVACY.md).

## Verifying downloads

Official builds are published only on the [Releases page](https://github.com/Khotyz/ClipKnife/releases) and are built by the public GitHub Actions workflow. Do not run copies from other sources.
