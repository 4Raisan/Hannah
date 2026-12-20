<p align="center"><picture>
  <source media="(prefers-reduced-motion: reduce)" srcset="assets/hannah-banner.svg">
  <img src="assets/hannah-banner-motion.svg" alt="Hannah — Focus on the lecture. Hannah handles attendance." width="580">
</picture></p>

<p align="center">
  <img src="https://img.shields.io/badge/Version-v1.2.0-00D26A?style=flat&labelColor=111827" height="20" alt="Version v1.2.0"> <img src="https://img.shields.io/badge/OS-Windows%20%7C%20Linux%20%7C%20macOS-06B6D4?style=flat&labelColor=111827" height="20" alt="Windows, Linux, macOS"> <img src="https://img.shields.io/badge/.NET-10-8B5CF6?style=flat&labelColor=111827" height="20" alt=".NET 10"> <a href="#license"><img src="https://img.shields.io/badge/License-MIT-10B981?style=flat&labelColor=111827" height="20" alt="MIT License"></a>
</p>

<p align="center">
  A local desktop companion for Windows, Linux, and macOS built specifically for <strong>two-step attendance panels (4-digit OTP / security code + rolling 2-digit verification PIN)</strong>, checking live freshness across frames and submitting cleanly via your installed app or main browser.<br>
  <a href="https://github.com/4Raisan/Hannah/releases/latest">Download Hannah</a>
</p>

> **A Note from the Developer**
>
> Whether you're a sleeper, a daydreamer, or a night learner, we all have our own struggles with lectures. I built Hannah because I've been there too. **If you can't focus now, at least record the lecture. Give yourself another chance to learn later.**
>
> And who knows? Maybe a lecture recorder is the next thing I build when I get bored. :))

## Download

See the [release guide](Release/README.md) for platform requirements. Build outputs stay local until separately published.

## What it does

- **Window and screen capture**: Captures target lecture or replay windows on Windows with Windows Graphics Capture (`WGC`) + `PrintWindow` fallback (and native screen capture on Linux/macOS).
- **On-Device OCR + QR Verification**: Extracts multi-digit OTP and rolling 2-digit verification codes locally via `Windows.Media.Ocr` / `tesseract` and `ZXing.Net`, including slashed-zero disambiguation.
- **Freshness & Timing Protection**: Tracks live verification code rollovers across frames, waits safely for browser location checks to settle, and recovers mid-flow if a submission page is already open.
- **Portal control** on Windows uses AttendON UI Automation. Linux and macOS open the portal for manual completion.
- **Instant Audio Alerts**: Discovers custom warning tracks or plays built-in tones natively through Windows Media Foundation (`MMF`), `paplay`/`aplay` (Linux), or `afplay` (macOS).
- **Polished Desktop UI**: Dark, Light, and Forest themes, crisp scaled layout, collapsible live **Activity log**, in-app **Update** sync with GitHub Releases, and a **★ Star on GitHub** edge button.

## How it works

![Hannah architecture](assets/architecture.svg)

## Update checks & privacy

- All frame capture, OCR, QR decoding, and UI Automation run **100% locally** on your machine; no screenshots, captions, URLs, or form fields leave your device.
- On startup, Hannah makes one read-only HTTPS request to the public GitHub Releases API (`https://api.github.com/repos/4Raisan/Hannah/releases/latest`) with no local user data. If offline or unreachable, it fails silently; if a newer stable release tag is published, an **Update** button appears on the bottom edge of the app.
- Preferences and logs are stored locally under `%LocalAppData%\Hannah\` (Windows), `~/.local/share/hannah/` (Linux), or `~/Library/Application Support/Hannah/` (macOS).

## Build from source

Requires the **.NET 10 SDK** (`x64`/`arm64`), plus **Inno Setup 6** (Windows Setup) or **Python 3 with lzma** (Linux `.deb`):

```powershell
# Windows Portable + Setup
pwsh -NoProfile -ExecutionPolicy Bypass -File scripts\build-release.ps1

# Linux Portable + .deb & macOS binaries (also builds .pkg on macOS)
pwsh -NoProfile -ExecutionPolicy Bypass -File scripts\build-cross-platform.ps1
```

Or launch directly during development:

```powershell
dotnet run --project src\Hannah.csproj                 # Windows native WinForms
dotnet run --project src-cross\Hannah.Desktop\Hannah.Desktop.csproj   # Cross-platform Avalonia
```

| Directory | Purpose | Docs |
|---|---|---|
| [`src/`](src) | Windows C# / `.NET 10` WinForms, WGC capture, OCR, and UI Automation source | [src/README.md](src/README.md) |
| [`src-cross/`](src-cross/Hannah.Desktop) | Cross-platform Avalonia `.NET 10` edition for Linux & macOS | [Hannah.Desktop.csproj](src-cross/Hannah.Desktop/Hannah.Desktop.csproj) |
| [`assets/`](assets) | Official vector logo, logo-animated banner, architecture SVG, and `Hannah.ico` | [assets/README.md](assets/README.md) |
| [`Release/`](Release) | Windows, Linux, and macOS distribution guides | [Release/README.md](Release/README.md) |
| [`installer/`](installer) | Inno Setup 6 installer script (`Hannah-1.2.0-Windows-x64-Setup.exe`) | [installer/README.md](installer/README.md) |
| [`scripts/`](scripts) | Scripts for icons, headless checks, and Windows / Linux / macOS builds | [scripts/README.md](scripts/README.md) |
| [`.github/workflows/`](.github/workflows) | GitHub Actions multi-OS CI workflow (Windows, Linux, macOS) | [ci.yml](.github/workflows/ci.yml) |

## Support

[Star Hannah](https://github.com/4Raisan/Hannah) on GitHub if it saves you time, or [open an issue](https://github.com/4Raisan/Hannah/issues) for bug reports and feature ideas.

## License

MIT · Copyright © 2026 4Raisan. Third-party dependencies retain their own licenses.
