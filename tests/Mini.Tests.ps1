# Exercise the prerequisite script in an isolated PowerShell process.
# No network requests, package installation or changes to Windows capabilities.
param([string]$Scenario)
$ErrorActionPreference = 'Stop'
if (-not $Scenario) {
    $cases = [ordered]@{
        ready=0; runtime=0; ocr=0; both=0; disconnected=31; badSignature=32
        installFailure=33; ocrFailure=34; restart=30; stillBroken=35; timeout=36
    }
    foreach ($case in $cases.Keys) {
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath -Scenario $case
        if ($LASTEXITCODE -ne $cases[$case]) { throw "$case returned $LASTEXITCODE, expected $($cases[$case])" }
        Write-Host "PASS: Mini $case"
    }
    exit 0
}
$script:runtime = $Scenario -in 'ready','ocr','ocrFailure'
$script:ocr = $Scenario -notin 'ocr','ocrFailure','both'
$script:attempts = 0
function Start-Process($FilePath,$ArgumentList,[switch]$PassThru,$WindowStyle) {
    $app = $FilePath -like '*Hannah.exe'
    $status = if ($app) {
        if (!$script:runtime -or $Scenario -eq 'stillBroken') { -1 }
        elseif (!$script:ocr) { 20 }
        else { 0 }
    } else {
        if ($Scenario -eq 'badSignature' -or $script:runtime) { throw 'Unexpected runtime installation' }
        $script:runtime = $true
        if ($Scenario -eq 'restart') { 3010 } elseif ($Scenario -eq 'installFailure') { 1603 } else { 0 }
    }
    $mock = [pscustomobject]@{ ExitCode=$status; Finished=($app -or $Scenario -ne 'timeout') }
    $mock | Add-Member ScriptMethod WaitForExit { param($milliseconds) return $this.Finished }
    return $mock
}
function Invoke-WebRequest($Uri,[switch]$UseBasicParsing,$OutFile,$TimeoutSec) {
    $script:attempts++
    if ($Scenario -eq 'disconnected' -or $script:attempts -eq 1) { throw 'Simulated download failure' }
}
function Start-Sleep($Seconds) {}
function Get-AuthenticodeSignature($LiteralPath) {
    $subject = if ($Scenario -eq 'badSignature') { 'O=Other' } else { 'CN=Microsoft Corporation, O=Microsoft Corporation, C=US' }
    return @{ Status='Valid'; SignerCertificate=@{ Subject=$subject } }
}
function Add-WindowsCapability([switch]$Online,$Name) {
    if ($Scenario -eq 'ocrFailure' -or $script:ocr) { throw 'Simulated Windows Update failure' }
    $script:ocr = $true
    return @{ RestartNeeded=$false }
}
& "$PSScriptRoot\..\installer\Ensure-Dependencies.ps1"
exit $LASTEXITCODE
