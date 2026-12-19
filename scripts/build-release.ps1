$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $root "src\Hannah.csproj"
$stageRoot = Join-Path $root "obj\release-staging"
$portableStage = Join-Path $stageRoot "portable"
$releaseWin = Join-Path $root "Release"
$version = ([xml](Get-Content $csproj -Raw)).Project.PropertyGroup.Version
$portableExeDest = Join-Path $releaseWin "Hannah-$version-Windows-x64-Portable.exe"
$setupExeDest = Join-Path $releaseWin "Hannah-$version-Windows-x64-Setup.exe"
New-Item -ItemType Directory -Path $portableStage, $releaseWin -Force | Out-Null

# Find .NET 10 SDK
$dotnetCandidates = @(
    (Join-Path $env:LocalAppData "Microsoft\dotnet\dotnet.exe"),
    (Join-Path $env:ProgramFiles "dotnet\dotnet.exe")
)
$cmdDotnet = Get-Command "dotnet.exe" -ErrorAction SilentlyContinue
if ($cmdDotnet -and $cmdDotnet.Source -and ($dotnetCandidates -notcontains $cmdDotnet.Source)) {
    $dotnetCandidates += $cmdDotnet.Source
}
$dotnetExe = $null
foreach ($cand in $dotnetCandidates) {
    if (-not (Test-Path $cand)) { continue }
    $sdks = & $cand --list-sdks 2>$null
    if ($sdks -match '^10\.') { $dotnetExe = $cand; break }
}
if (-not $dotnetExe) { throw ".NET 10 SDK not found in %LocalAppData%\Microsoft\dotnet or %ProgramFiles%\dotnet." }
Write-Host "Using .NET 10 SDK at: $dotnetExe"

$prevDotnetRoot = $env:DOTNET_ROOT
$prevMultilevel = $env:DOTNET_MULTILEVEL_LOOKUP
try {
    $env:DOTNET_ROOT = Split-Path -Parent $dotnetExe
    if ($env:DOTNET_ROOT -ne (Join-Path $env:ProgramFiles "dotnet")) {
        $env:DOTNET_MULTILEVEL_LOOKUP = "0"
    }

    $miniStage = Join-Path $stageRoot "mini"
    & $dotnetExe publish $csproj -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o $miniStage
    if ($LASTEXITCODE -ne 0) { throw "Mini publish failed" }

    Write-Host "=== 3. Publishing offline single-file Windows Portable (all dependencies bundled) ==="
    & $dotnetExe publish $csproj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None -p:DebugSymbols=false `
        -o $portableStage
    if ($LASTEXITCODE -ne 0) { throw "Portable single-file publish failed with exit code $LASTEXITCODE" }

}
finally {
    $env:DOTNET_ROOT = $prevDotnetRoot
    $env:DOTNET_MULTILEVEL_LOOKUP = $prevMultilevel
}

Get-ChildItem $stageRoot -Filter "*.pdb" -Recurse | Remove-Item -Force -ErrorAction SilentlyContinue

Write-Host "=== 5. Packaging Windows Portable EXE ==="
$builtPortableExe = Join-Path $portableStage "Hannah.exe"
if (-not (Test-Path $builtPortableExe)) { throw "Missing published portable executable at $builtPortableExe" }
Copy-Item $builtPortableExe $portableExeDest -Force

$isccCandidates = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LocalAppData\Programs\Inno Setup 6\ISCC.exe"
)
$iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    $cmd = Get-Command "ISCC.exe" -ErrorAction SilentlyContinue
    if ($cmd) { $iscc = $cmd.Source }
}
if (-not $iscc) { throw "Inno Setup 6 compiler (ISCC.exe) not found. Install JRSoftware.InnoSetup." }

& $iscc (Join-Path $root "installer\Hannah.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed with exit code $LASTEXITCODE" }

& $iscc /DMini (Join-Path $root "installer\Hannah.iss")
if ($LASTEXITCODE -ne 0) { throw "Mini compilation failed" }
Get-Item $portableExeDest, $setupExeDest, (Join-Path $releaseWin "Hannah-$version-Windows-x64-Setup-Mini.exe") | Select-Object Name, Length
