# Hannah 1.2.0

Choose a file for your operating system and processor. Setup installs Hannah. Portable runs directly where the operating system requirements below are met.

## Windows x64

- **Portable** includes the .NET Desktop runtime and runs without installation.
- **Setup** includes that runtime, adds shortcuts and an uninstaller, and offers to launch Hannah after installation.
- **Setup Mini** requires administrator access. It checks the app before installing. If needed, it downloads the signed Microsoft .NET 10 Desktop runtime and requests English OCR from Windows Update. Stay connected until the check finishes. If a restart is required, restart Windows and run Mini again. Offline Setup avoids the runtime download but still needs Windows OCR.

Sign in to AttendON and allow location access. Setup cannot grant those permissions for you.

Choose the Zoom meeting and set Attendance rounds before arming. Use minus and plus to select Continuous or 1–99 rounds. Continuous keeps watching until Stop. A positive number stops after that many confirmed rounds. Each new four-digit code starts a round as soon as both codes are readable in consecutive frames. A changing two-digit PIN alone does not start a round. Keep the PC awake. Zoom must rejoin the meeting itself.

If AttendON does not respond after submission, check the portal before manually trying again. Hannah waits for a definite outcome to avoid submitting twice.

## Linux x64

Use sudo apt install ./Hannah-1.2.0-Linux-x64-Setup.deb on compatible Debian or Ubuntu systems. The portable needs execute permission, Tesseract with English data, desktop capture tools and xdg-open.

## macOS

Choose arm64 for Apple silicon or x64 for Intel. Direct binaries require execute permission, Tesseract on PATH and Screen Recording access. macOS may block unsigned builds.

Linux and macOS are portal companions for manual completion. The Windows attendance counter and automatic submission are unavailable there.
