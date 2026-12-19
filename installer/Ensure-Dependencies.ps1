# Executed by Mini before Inno copies any application files.
param([switch]$CheckOnly)
$ErrorActionPreference = 'Stop'
$env:DOTNET_DISABLE_GUI_ERRORS = '1'
$application = Join-Path $PSScriptRoot 'Hannah.exe'

function Get-HannahDependencyStatus {
    $child = Start-Process -FilePath $application -ArgumentList '--check-dependencies' -PassThru -WindowStyle Hidden
    if (-not $child.WaitForExit(30000)) {
        $child.Kill()
        throw 'The application dependency test timed out.'
    }
    return $child.ExitCode
}

function Install-HannahDesktopRuntime {
    $package = Join-Path $PSScriptRoot 'desktop-runtime.exe'
    $uri = 'https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe'
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $ProgressPreference = 'SilentlyContinue'
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            Invoke-WebRequest -Uri $uri -UseBasicParsing -OutFile $package -TimeoutSec 120
            break
        } catch {
            if ($attempt -eq 3) { exit 31 }
            Start-Sleep -Seconds (2 * $attempt)
        }
    }
    $signature = Get-AuthenticodeSignature -LiteralPath $package
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(^|, )O=Microsoft Corporation(,|$)') { exit 32 }
    $setup = Start-Process -FilePath $package -ArgumentList '/install /quiet /norestart' -PassThru -WindowStyle Hidden
    if (-not $setup.WaitForExit(600000)) { exit 36 }
    if ($setup.ExitCode -in 1641,3010) { exit 30 }
    if ($setup.ExitCode -ne 0) { exit 33 }
}

try {
    $status = Get-HannahDependencyStatus
    if ($CheckOnly -or $status -eq 0) { exit $status }
    if ($status -eq 21) { exit 21 }
    if ($status -ne 20) {
        Install-HannahDesktopRuntime
        $status = Get-HannahDependencyStatus
    }
    if ($status -eq 20) {
        try {
            $capability = Add-WindowsCapability -Online -Name 'Language.OCR~~~en-US~0.0.1.0'
            if ($capability.RestartNeeded) { exit 30 }
        } catch { exit 34 }
        $status = Get-HannahDependencyStatus
    }
    if ($status -ne 0) { exit 35 }
    exit 0
} catch { exit 37 }
