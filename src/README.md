# Source Code (`src/`)

Core C# / `.NET 10` Windows application source ([`Hannah.csproj`](Hannah.csproj)).

## Modules

| File | Responsibility |
|---|---|
| [`Program.cs`](Program.cs) | Application entry point, CLI flags (`--probe`, `--test-warning`, `--replay-window`), single-instance mutex/tray restore, main `HannahWindow` UI, DPI scaling, settings persistence, GitHub Release update check, and `Desktop` capture/audio/Media Foundation helpers |
| [`ModernControls.cs`](ModernControls.cs) | Dark/Light/Forest themes (`Theme`, `ThemePalette`), buffered panels (`CardPanel`, `BufferedTableLayoutPanel`), custom `ModernButton`, `ModernSlider`, `StatusPill`, `ActivityLogRail`, `PopupScrim`, `PopupScrollPanel`, `ModernDropdown`, and visual `SourcePicker` |
| [`WindowCapture.cs`](WindowCapture.cs) | Occlusion-proof 3-tier window capture (`WGC` via `Direct3D11` -> `PrintWindow` -> `CopyFromScreen`) with blank-frame detection |
| [`Recognition.cs`](Recognition.cs) | ZXing QR validation, Windows OCR (`Windows.Media.Ocr`), caption/code parsing with slashed-zero & split-line recovery, and `PinTracker` freshness filtering |
| [`AttendOn.cs`](AttendOn.cs) | Windows UI Automation target resolver & browser launcher for portal shortcuts/URLs, OTP/PIN entry, and confirmation handling |
| [`AttendanceRun.cs`](AttendanceRun.cs) | Live watch loop and VLC replay state machine (`Captions`, `WatchAsync`, `ReplayAsync`, simultaneous OTP+PIN trigger) |
| [`ActivityLog.cs`](ActivityLog.cs) | Thread-safe timestamped file & console logger persisted under `%LocalAppData%\Hannah\activity-log.txt` |

## Run Locally

```powershell
dotnet run --project src\Hannah.csproj
```
