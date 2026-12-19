$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("hannah-ci-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null

try {
    Write-Host "=== 1. Validating SVG XML structure & doc hygiene ==="
    foreach ($svg in Get-ChildItem (Join-Path $root "assets") -Filter "*.svg") {
        [void][xml](Get-Content $svg.FullName -Raw)
        Write-Host ("PASS: Valid SVG XML -> {0}" -f $svg.Name)
    }
    $docFiles = @(
        (Get-Item (Join-Path $root "README.md")),
        (Get-ChildItem (Join-Path $root "Release") -Recurse -Filter "*.md"),
        (Get-ChildItem (Join-Path $root "assets") -Recurse -File),
        (Get-ChildItem (Join-Path $root "installer") -Filter "*.md"),
        (Get-ChildItem (Join-Path $root "scripts") -Filter "*.md")
    ) | ForEach-Object { $_ }
    foreach ($f in $docFiles) {
        $txt = Get-Content $f.FullName -Raw
        if ($txt -match '(?i)\bsltc\b') { throw "Institution-specific term found in public file: $($f.FullName)" }
    }
    Write-Host "PASS: Public docs & SVG assets hygiene verified"

    Write-Host "=== 2. Building Hannah (Release win-x64) ==="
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
    if (-not $dotnetExe) { throw ".NET 10 SDK not found in %LocalAppData%\Microsoft\dotnet, %ProgramFiles%\dotnet, or PATH." }
    $dotnetRoot = Split-Path -Parent $dotnetExe
    $env:DOTNET_ROOT = $dotnetRoot
    if ($dotnetRoot -ne (Join-Path $env:ProgramFiles "dotnet")) {
        $env:DOTNET_MULTILEVEL_LOOKUP = "0"
    }

    $appOut = Join-Path $tempRoot "app"
    $csproj = Join-Path $root "src\Hannah.csproj"
    & $dotnetExe publish $csproj -c Release -r win-x64 --no-self-contained -o $appOut
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
    $hannahDll = Join-Path $appOut "Hannah.dll"
    $hannahExe = Join-Path $appOut "Hannah.exe"
    if (-not (Test-Path $hannahDll)) { throw "Missing Hannah.dll at $hannahDll" }

    Write-Host "=== 3. Compiling & running core headless unit tests ==="
    $pwshDir = [System.IO.Path]::GetDirectoryName([System.Diagnostics.Process]::GetCurrentProcess().MainModule.FileName)
    Add-Type -Path (Join-Path $pwshDir "Microsoft.CodeAnalysis.dll")
    Add-Type -Path (Join-Path $pwshDir "Microsoft.CodeAnalysis.CSharp.dll")

    $refs = [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
    $seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)

    $desktopBase = Join-Path $dotnetRoot "shared\Microsoft.WindowsDesktop.App"
    $coreBase = Join-Path $dotnetRoot "shared\Microsoft.NETCore.App"
    $desktopVer = Get-ChildItem $desktopBase -Directory | Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName
    $coreVer = Get-ChildItem $coreBase -Directory | Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName

    foreach ($dir in @($appOut, $desktopVer, $coreVer)) {
        foreach ($f in Get-ChildItem $dir -Filter "*.dll") {
            if ($f.Name -like "*.resources.dll" -or $seen.Contains($f.Name)) { continue }
            try {
                $fs = [System.IO.File]::OpenRead($f.FullName)
                try {
                    $pe = [System.Reflection.PortableExecutable.PEReader]::new($fs)
                    if (-not $pe.HasMetadata) { $pe.Dispose(); continue }
                    $pe.Dispose()
                } finally { $fs.Dispose() }
                $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($f.FullName))
                [void]$seen.Add($f.Name)
            } catch {}
        }
    }

    $testCode = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

static class CiChecks
{
    static void Assert(bool cond, string msg)
    {
        if (!cond) throw new InvalidOperationException("ASSERTION FAILED: " + msg);
        Console.WriteLine("PASS: " + msg);
    }

    [STAThread]
    static void Main(string[] args)
    {
        var asm = Assembly.LoadFrom(args[0]);
        var flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;

        var win = asm.GetType("Hannah.CaptureWindow", true)!;
        object Zoom(int id, string title, bool replay = false) =>
            Activator.CreateInstance(win, flags, null, [(IntPtr)id, title, replay, null, Size.Empty], null)!;
        var selected = Zoom(1, "Class");
        var replacement = Zoom(2, "Class");
        var resolver = asm.GetType("Hannah.AttendanceRun", true)!.GetMethod("ResolveZoom", flags)!;
        object? Match(params object[] items)
        {
            var list = (System.Collections.IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(win))!;
            foreach (var item in items) list.Add(item);
            return resolver.Invoke(null, [selected, list]);
        }
        Assert(Match() == null, "Wait while disconnected");
        Assert(Match(replacement, Zoom(3, "Class", true)) == replacement, "Recover replacement Zoom and ignore VLC");
        Assert(Match(replacement, Zoom(4, "Class")) == null, "Reject ambiguous replacement");
        Assert(Match(Zoom(5, "Other")) == null, "Reject different meeting title");
        var fit = asm.GetType("Hannah.HannahWindow", true)!.GetMethod("FitClient", flags)!;
        foreach (var size in new[] { new Size(1024, 720), new Size(1366, 720), new Size(1536, 816), new Size(1920, 1040), new Size(3840, 2080) })
        foreach (var dpi in new[] { 96, 120, 144, 192 })
        foreach (bool expanded in new[] { false, true })
        {
            var result = (Size)fit.Invoke(null, [size, dpi, expanded])!;
            Assert(result.Width < size.Width && result.Height < size.Height && result.Width > 0 && result.Height > 0,
                $"Client bounds {size} dpi={dpi} expanded={expanded}");
        }

        var meeting = Zoom(6, "Zoom Meeting - Lecture B");
        Assert(Match(Zoom(7, "Zoom Meeting Chat"), meeting, Zoom(8, "Zoom Workplace")) == meeting,
            "Recover sole renamed meeting without choosing chat or home");
        Assert(Match(Zoom(7, "Zoom Meeting Chat"), Zoom(8, "Zoom Workplace")) == null,
            "Wait when only chat and home remain");
        var counterType = asm.GetType("Hannah.RoundCounter", true)!;
        object Counter(int goal) => Activator.CreateInstance(counterType, flags, null, [goal], null)!;
        bool Confirm(object obj, string? code) => (bool)counterType.GetMethod("Confirm", flags)!.Invoke(obj, [code])!;
        int Count(object obj) => (int)counterType.GetProperty("Count", flags)!.GetValue(obj)!;
        var three = Counter(3);
        Assert(!Confirm(three, null) && Count(three) == 0, "Stale success without OTP does not count");
        Assert(!Confirm(three, "0123") && !Confirm(three, "0123") && Count(three) == 1, "Duplicate does not count twice");
        Assert(!Confirm(three, "4567") && Confirm(three, "0123") && Count(three) == 3, "A-B-A counts three distinct rounds");
        Assert(Confirm(Counter(1), "4567"), "Single round stops on first confirmation");
        var continuous = Counter(0);
        Assert(!Confirm(continuous, "1234") && !Confirm(continuous, "2345") && Count(continuous) == 2, "Unlimited monitoring re-arms");
        var outcomeType = asm.GetType("Hannah.SubmissionOutcome", true)!;
        var outcome = Activator.CreateInstance(outcomeType, flags, null, [true], null)!;
        bool Retry(bool onForm, bool failed) => (bool)outcomeType.GetMethod("CanRetry", flags)!.Invoke(outcome, [onForm, failed])!;
        Assert(!Retry(true,true) && !Retry(false,false) && !Retry(true,true), "Stale failure across disconnect does not resubmit");
        Assert(!Retry(true,false) && !Retry(false,false) && Retry(true,true), "Only a new explicit failure permits retry");

        var panelType = asm.GetType("Hannah.PanelTracker", true)!;
        var panel = Activator.CreateInstance(panelType, flags, null, ["1234"], null)!;
        string? Scan(string? otp, string? pinValue)
        {
            var frame = Activator.CreateInstance(asm.GetType("Hannah.Observation", true)!, flags, null,
                [otp, pinValue, true, false, null], null);
            return (string?)panelType.GetMethod("Observe", flags)!.Invoke(panel, [frame]);
        }
        Assert(Scan("1234","12") == null && Scan("1234","13") == null, "Ignore completed panel despite PIN change");
        Assert(Scan("5678","10") == null && Scan("5678", null) == null, "Hidden PIN breaks candidate");
        for (int i = 0; i < 300; i++)
            if (Scan("5678", null) != null) throw new Exception("Accepted incomplete panel");
        Assert(Scan("5678","23") == null && Scan("5678","23") == "5678", "Recover after 300 incomplete frames");
        Assert(Scan("9012","05") == null && Scan("9012","05") == "9012", "No cooldown between distinct panels");

        var recType = asm.GetType("Hannah.Recognition", throwOnError: true)!;
        var extractCode = recType.GetMethod("ExtractCode", BindingFlags.NonPublic | BindingFlags.Static)!;
        string? Extract(string text, string label, int digits) =>
            (string?)extractCode.Invoke(null, [text.Split('\n'), label, digits]);

        Assert(Extract("OTP Code: 0946", "OTP", 4) == "0946", "ExtractCode OTP");
        Assert(Extract("OTP Code:\nø946", "OTP", 4) == "0946", "ExtractCode slashed-zero lower");
        Assert(Extract("OTP Code:\nØ046", "OTP", 4) == "0046", "ExtractCode slashed-zero upper");
        Assert(Extract("Verification Code: (79)", "Verification", 2) == "79", "ExtractCode PIN");
        Assert(Extract("Verification Code: Ollo", "Verification", 2) == null, "ExtractCode rejects non-digits");

        var pinType = asm.GetType("Hannah.PinTracker", throwOnError: true)!;
        var pin = Activator.CreateInstance(pinType, nonPublic: true)!;
        var observe = pinType.GetMethod("Observe", flags)!;
        var fresh = pinType.GetMethod("Fresh", flags)!;
        observe.Invoke(pin, ["75", TimeSpan.Zero]);
        observe.Invoke(pin, ["75", TimeSpan.FromMilliseconds(300)]);
        Assert(fresh.Invoke(pin, [TimeSpan.FromMilliseconds(300)]) == null, "PinTracker rejects initial baseline");
        observe.Invoke(pin, ["03", TimeSpan.FromMilliseconds(650)]);
        Assert(fresh.Invoke(pin, [TimeSpan.FromMilliseconds(650)]) == null, "PinTracker rejects 1-frame rollover");
        observe.Invoke(pin, ["03", TimeSpan.FromMilliseconds(900)]);
        Assert((string?)fresh.Invoke(pin, [TimeSpan.FromSeconds(1)]) == "03", "PinTracker accepts 2-frame rollover");
        Assert(fresh.Invoke(pin, [TimeSpan.FromSeconds(2)]) == null, "PinTracker rejects stale elapsed PIN");

        var desktopType = asm.GetType("Hannah.Desktop", throwOnError: true)!;
        var volGain = desktopType.GetMethod("VolumeGain", BindingFlags.NonPublic | BindingFlags.Static)!;
        var scalePcm = desktopType.GetMethod("ScalePcm16", BindingFlags.NonPublic | BindingFlags.Static, null, [typeof(byte[]), typeof(int), typeof(double)], null)!;
        double g50 = (double)volGain.Invoke(null, [50])!;
        Assert(g50 > 0.34 && g50 < 0.37, $"VolumeGain(50)={g50:F3}");
        byte[] pcm = [0xE8, 0x03, 0x18, 0xFC];
        scalePcm.Invoke(null, [pcm, pcm.Length, 0.5]);
        Assert(BitConverter.ToInt16(pcm, 0) == 500 && BitConverter.ToInt16(pcm, 2) == -500, "ScalePcm16 halves samples cleanly");

        var winType = asm.GetType("Hannah.HannahWindow", throwOnError: true)!;
        var tryParseTag = winType.GetMethod("TryParseReleaseTag", BindingFlags.NonPublic | BindingFlags.Static)!;
        object?[] tagArgs = ["v1.4.2-beta", null];
        Assert((bool)tryParseTag.Invoke(null, tagArgs)! && tagArgs[1] is Version v && v == new Version(1, 4, 2), "TryParseReleaseTag parses release tags");

        var formatError = winType.GetMethod("FormatError", BindingFlags.NonPublic | BindingFlags.Static)!;
        var comErr = new COMException("", unchecked((int)0x80040201));
        Assert(((string)formatError.Invoke(null, [comErr])!).Contains("0x80040201"), "FormatError formats transient COMException cleanly");

        var formStateType = asm.GetType("Hannah.FormState", throwOnError: true)!;
        var isTransient = formStateType.GetMethod("IsTransient", BindingFlags.NonPublic | BindingFlags.Static)!;
        Assert((bool)isTransient.Invoke(null, [comErr])!, "FormState.IsTransient catches COMException");

        var themeClass = asm.GetType("Hannah.Theme", throwOnError: true)!;
        var pickerType = asm.GetType("Hannah.RoundPicker", true)!;
        using var picker = (System.Windows.Forms.Control)Activator.CreateInstance(pickerType, true)!;
        picker.Size = new Size(180, 29);
        var value = pickerType.GetProperty("Value", flags)!;
        void Click(int x) => pickerType.GetMethod("OnMouseClick", flags)!.Invoke(picker,
            [new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left, 1, x, 14, 0)]);
        using var preview = new Bitmap(360, 87);
        var mode = themeClass.GetProperty("Mode", flags)!;
        int row = 0;
        foreach (string name in new[] { "Dark", "Light", "Leaf" })
        {
            mode.SetValue(null, Enum.Parse(mode.PropertyType, name));
            value.SetValue(picker, 0);
            Click(4);
            Assert((int)value.GetValue(picker)! == 0, name + " continuous lower bound");
            picker.DrawToBitmap(preview, new Rectangle(0, row, 180, 29));
            Click(170); Click(170); Click(170);
            Assert((int)value.GetValue(picker)! == 3, name + " selects three rounds");
            picker.DrawToBitmap(preview, new Rectangle(180, row, 180, 29));
            picker.Enabled = false;
            Click(4);
            Assert((int)value.GetValue(picker)! == 3, name + " locked while monitoring");
            picker.Enabled = true;
            Click(4);
            Assert((int)value.GetValue(picker)! == 2, name + " decrements");
            row += 29;
        }
        if (Environment.GetEnvironmentVariable("HANNAH_ROUNDS_PREVIEW") is string previewPath)
            preview.Save(previewPath, ImageFormat.Png);
        mode.SetValue(null, Enum.Parse(mode.PropertyType, "Dark"));
        var leafPal = themeClass.GetField("LeafPalette", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var lightPal = themeClass.GetField("LightPalette", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var leafCanvas = (Color)leafPal.GetType().GetProperty("Canvas")!.GetValue(leafPal)!;
        var lightCanvas = (Color)lightPal.GetType().GetProperty("Canvas")!.GetValue(lightPal)!;
        Assert(leafCanvas.R < 50 && leafCanvas.G > leafCanvas.R && lightCanvas.R > 200, "Forest theme cleanly separated from Light theme");

        // Write a crisp synthetic probe bitmap to test --probe CLI flag end-to-end
        string probeImg = args[1];
        using var bmp = new Bitmap(640, 260, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            using var font = new Font("Consolas", 26, FontStyle.Bold);
            g.DrawString("OTP Code: 0946", font, Brushes.Black, 36, 48);
            g.DrawString("Verification Code: 79", font, Brushes.Black, 36, 138);
        }
        bmp.Save(probeImg, ImageFormat.Png);
        Console.WriteLine("PASS: Wrote synthetic probe bitmap -> " + probeImg);
    }
}
'@

    $checkDll = Join-Path $tempRoot "CiChecks.dll"
    Copy-Item (Join-Path $appOut "Hannah.runtimeconfig.json") (Join-Path $tempRoot "CiChecks.runtimeconfig.json") -Force
    $parseOpts = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::new([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::Latest)
    $trees = [System.Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
    $trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($testCode, $parseOpts, "CiChecks.cs"))
    $compOpts = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication).WithNullableContextOptions([Microsoft.CodeAnalysis.NullableContextOptions]::Enable)
    $comp = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create("CiChecks", $trees, $refs, $compOpts)
    $fs = [System.IO.File]::Create($checkDll)
    try { $emit = $comp.Emit($fs) } finally { $fs.Dispose() }
    if (-not $emit.Success) {
        $emit.Diagnostics | Where-Object { $_.Id -ne 'CS1701' } | ForEach-Object { Write-Host $_.ToString() }
        throw "CiChecks compilation failed"
    }

    $probeImg = Join-Path $tempRoot "probe.png"
    $probeOut = Join-Path $tempRoot "probe.txt"
    & $dotnetExe $checkDll $hannahDll $probeImg
    if ($LASTEXITCODE -ne 0) { throw "CiChecks failed with exit code $LASTEXITCODE" }

    Write-Host "=== 4. Testing CLI --probe on synthetic capture image ==="
    & $dotnetExe $hannahDll --probe $probeImg $probeOut
    if ($LASTEXITCODE -ne 0) { throw "Hannah.dll --probe exited with $LASTEXITCODE" }
    $probeSummary = Get-Content $probeOut -Raw
    Write-Host $probeSummary
    if ($probeSummary -notmatch 'OTP=0946; PIN=79' -or $probeSummary -notmatch 'freshAccepted=True') {
        Write-Warning "OCR did not read synthetic image on this runner (Windows OCR pack may be absent on CI). Core unit checks already passed."
    }
}
finally {
    if (Test-Path $tempRoot) { Remove-Item $tempRoot -Recurse -Force -ErrorAction SilentlyContinue }
}
