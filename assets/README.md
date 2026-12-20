# Brand & Diagram Assets (`assets/`)

> **Tagline**: *Focus on the lecture. Hannah handles attendance.*

## Files

| Asset | Dimensions | Usage |
|---|---|---|
| [`hannah-logo.svg`](hannah-logo.svg) | `1024×1024` vector SVG | Official minimalist monochrome viewfinder + upward mark emblem |
| [`hannah-banner-motion.svg`](hannah-banner-motion.svg) | `700×164` animated SVG | Primary GitHub header lockup with rotating scan arc and adaptive light/dark text |
| [`hannah-banner.svg`](hannah-banner.svg) | `700×164` static SVG | Reduced-motion fallback header lockup |
| [`architecture.svg`](architecture.svg) | `1200×760` vector SVG | Iconographic local capture, OCR/QR, freshness gate, portal UIA, and GitHub update check architecture diagram |
| [`Hannah.ico`](Hannah.ico) | Multi-resolution (`16, 24, 32, 48, 64, 128, 256` px PNG) | Embedded Windows `.exe`, taskbar, tray, and installer icon |

## Regenerating `Hannah.ico`

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File scripts\generate-icon.ps1
```
