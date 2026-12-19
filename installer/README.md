# Windows setup

Run scripts/build-release.ps1 with PowerShell 7, .NET 10 SDK and Inno Setup 6. The full installer packages the portable self-contained application. Mini packages a framework-dependent single-file application and checks it before committing the installation.

Mini uses elevated Windows PowerShell to install missing dependencies. It validates the Microsoft Authenticode signature before running the downloaded Desktop runtime, requests missing English OCR through Windows servicing, and repeats the app probe. Failure returns to the installer with recovery guidance. Shared Windows components may remain installed after cancellation or a later failure. Test on a clean Windows VM before distribution.

Run tests/Mini.Tests.ps1 for simulated installer outcomes. Run dotnet run --project tests/Rearm -c Release to exercise monitoring with simulated windows and portal data.
