# Build Scripts (`scripts/`)

Automation scripts for icon rendering and full Windows release packaging.

## Scripts

| Script | Purpose |
|---|---|
| [`generate-icon.ps1`](generate-icon.ps1) | Renders the official vector logo (`assets/hannah-logo.svg`) cleanly into multi-resolution [`assets/Hannah.ico`](../assets/Hannah.ico) (`16..256` px) |
| [`run-checks.ps1`](run-checks.ps1) | Validates SVG XML, and runs headless OCR/PinTracker/theme/release checks (also used by GitHub Actions CI) |
| build-release.ps1 | Publish the Windows portable, full offline Setup and online Setup Mini with Inno Setup 6. |
| build-cross-platform.ps1 | Publish Linux and macOS binaries. Python 3 creates the Debian package. On macOS pkgbuild also creates installers. |

## Usage

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File scripts\build-release.ps1
```
