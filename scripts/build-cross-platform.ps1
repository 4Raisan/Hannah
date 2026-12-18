$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src-cross/Hannah.Desktop/Hannah.Desktop.csproj'
$version = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.Version
$dotnet = 'dotnet'
if ($IsWindows -and (Test-Path "$env:LocalAppData\Microsoft\dotnet\dotnet.exe")) {
    $dotnet = "$env:LocalAppData\Microsoft\dotnet\dotnet.exe"
}
foreach ($rid in 'linux-x64','osx-arm64','osx-x64') {
    $platform = if ($rid.StartsWith('linux')) { 'Linux' } else { 'macOS' }
    $arch = $rid.Split('-')[1]
    $out = Join-Path $root "Release"
    $stage = Join-Path $root "obj/cross-staging/$rid"
    New-Item -Type Directory -Force -Path $out | Out-Null
    $base = Join-Path $out "Hannah-$version-$platform-$arch"
    & $dotnet publish $project -c Release -r $rid --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o $stage
    if ($LASTEXITCODE) { throw "Publish failed for $rid" }
    Copy-Item "$stage/Hannah" "$base-Portable" -Force
    if ($platform -eq 'Linux') {
        $python = if ($IsWindows) { 'python' } else { 'python3' }
        & $python "$PSScriptRoot/package-deb.py" "$base-Portable" "$root/assets/hannah-logo.svg" "$base-Setup.deb" $version
        if ($LASTEXITCODE) { throw 'Debian packaging failed' }
    } elseif ($IsMacOS) {
        $contents = "$stage/pkg/Hannah.app/Contents"
        New-Item -Type Directory -Force -Path "$contents/MacOS" | Out-Null
        Copy-Item "$base-Portable" "$contents/MacOS/Hannah" -Force
        chmod 755 "$contents/MacOS/Hannah"
        if ($LASTEXITCODE) { throw 'Cannot set executable permissions' }
        (Get-Content "$PSScriptRoot/Info.plist" -Raw).Replace('@VERSION@',$version) | Set-Content "$contents/Info.plist"
        codesign --force --sign - "$stage/pkg/Hannah.app"
        if ($LASTEXITCODE) { throw 'Ad hoc signing failed' }
        pkgbuild --root "$stage/pkg" --identifier dev.raisan.hannah --version $version --install-location /Applications "$base-Setup.pkg"
        if ($LASTEXITCODE) { throw 'macOS packaging failed' }
    }
}
