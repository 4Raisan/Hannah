using System.Diagnostics;
using Avalonia;
using SkiaSharp;

namespace Hannah.Desktop;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--self-test"])
            return RunSelfTest();

        if (args is ["--probe", var imgPath, var outPath])
            return RunProbe(imgPath, outPath);

        if (args is ["--smoke-gui"])
            App.SmokeGuiMode = true;

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return 0;
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();

    private static int RunProbe(string imgPath, string outPath)
    {
        try
        {
            var sw = Stopwatch.StartNew();
            using var stream = File.OpenRead(imgPath);
            using var bmp = SKBitmap.Decode(stream) ?? throw new InvalidOperationException("Unable to decode image.");
            var res = PlatformBackend.ProbeImage(bmp);
            File.WriteAllText(outPath, $"QR={res.HasQr}; OTP={res.Otp}; PIN={res.Pin}; elapsed={sw.ElapsedMilliseconds}ms\n");
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(outPath, error.ToString());
            return 1;
        }
    }

    private static int RunSelfTest()
    {
        static void Assert(bool cond, string label)
        {
            if (!cond) throw new InvalidOperationException("ASSERTION FAILED: " + label);
            Console.WriteLine("PASS: " + label);
        }

        Assert(RecognitionParser.ExtractCode(["OTP Code: 0946"], "OTP", 4) == "0946", "ExtractCode OTP");
        Assert(RecognitionParser.ExtractCode(["OTP Code:", "ø946"], "OTP", 4) == "0946", "ExtractCode slashed-zero lower");
        Assert(RecognitionParser.ExtractCode(["OTP Code:", "Ø046"], "OTP", 4) == "0046", "ExtractCode slashed-zero upper");
        Assert(RecognitionParser.ExtractCode(["Verification Code: (79)"], "Verification", 2) == "79", "ExtractCode PIN");
        Assert(RecognitionParser.ExtractCode(["Verification Code: Ollo"], "Verification", 2) == null, "ExtractCode rejects non-digits");

        var pin = new PinTracker();
        pin.Observe("75", TimeSpan.Zero);
        pin.Observe("75", TimeSpan.FromMilliseconds(300));
        Assert(pin.Fresh(TimeSpan.FromMilliseconds(300)) == null, "PinTracker rejects initial baseline");
        pin.Observe("03", TimeSpan.FromMilliseconds(650));
        Assert(pin.Fresh(TimeSpan.FromMilliseconds(650)) == null, "PinTracker rejects 1-frame rollover");
        pin.Observe("03", TimeSpan.FromMilliseconds(900));
        Assert(pin.Fresh(TimeSpan.FromSeconds(1)) == "03", "PinTracker accepts 2-frame rollover");
        Assert(pin.Fresh(TimeSpan.FromSeconds(2)) == null, "PinTracker rejects stale elapsed");
        pin.Observe(null, TimeSpan.FromMilliseconds(1200));
        Assert(pin.Fresh(TimeSpan.FromMilliseconds(1200)) == null, "PinTracker resets when missing");

        double g50 = AudioSynth.VolumeGain(50);
        Assert(g50 > 0.34 && g50 < 0.37, $"AudioSynth.VolumeGain(50)={g50:F3}");
        byte[] wav = AudioSynth.CreateAlertWav(0.5);
        Assert(wav.Length > 44 && wav[0] == 'R' && wav[1] == 'I' && wav[8] == 'W', "AudioSynth.CreateAlertWav valid RIFF WAV");

        using (var qrBmp = PlatformBackend.CreateTestQrBitmap("HANNAH-TEST-0946"))
        {
            string? decoded = PlatformBackend.DecodeQr(qrBmp);
            Assert(decoded == "HANNAH-TEST-0946", $"ZXing SkiaSharp QR round-trip decoded '{decoded}'");
        }

        Assert(ReleaseChecker.TryParseReleaseTag("v1.5.2-rc1", out var rv) && rv == new Version(1, 5, 2), "ReleaseChecker.TryParseReleaseTag");
        Assert(Themes.Forest.CanvasHex == "#122C1E" && Themes.Light.CanvasHex == "#E9F0ED", "Forest vs Light palette contrast");

        string tmpSettings = Path.Combine(Path.GetTempPath(), $"hannah-set-{Guid.NewGuid():N}.txt");
        try
        {
            DesktopConfig.SaveSettings(new("", 62, "https://example.edu/mark", true, ThemeMode.Leaf), tmpSettings);
            var loaded = DesktopConfig.LoadSettings(tmpSettings);
            Assert(loaded.WarningVolume == 62 && loaded.ActivityLogExpanded && loaded.Theme == ThemeMode.Leaf, "Settings round-trip");
        }
        finally
        {
            if (File.Exists(tmpSettings)) File.Delete(tmpSettings);
        }

        Console.WriteLine($"ALL SELF-TESTS PASSED ON {System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier}");
        return 0;
    }
}
