using System.Diagnostics;
using System.Runtime.InteropServices;
using SkiaSharp;
using ZXing;
using ZXing.Common;

namespace Hannah.Desktop;

internal static class PlatformBackend
{
    private static readonly string[] AudioExts = [".mp3", ".wav", ".flac", ".m4a", ".ogg", ".aac", ".opus"];

    internal static List<CaptureSourceItem> DiscoverCaptureSources()
    {
        var list = new List<CaptureSourceItem>();
        if (OperatingSystem.IsLinux())
        {
            try
            {
                string? monitors = RunToolStdout("xrandr", "--listmonitors");
                if (!string.IsNullOrWhiteSpace(monitors))
                {
                    int idx = 1;
                    foreach (var line in monitors.Split('\n').Skip(1))
                    {
                        var trimmed = line.Trim();
                        if (trimmed.Length == 0) continue;
                        list.Add(new($"display-{idx}", $"Display {idx}", "Display", trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()));
                        idx++;
                    }
                }
            }
            catch { }
        }
        if (list.Count == 0)
            list.Add(new("display-primary", "Primary Display", "Display", "Full Screen"));

        foreach (string procName in new[] { "zoom", "vlc" })
        {
            try
            {
                if (Process.GetProcessesByName(procName).Length > 0)
                    list.Add(new($"proc-{procName}", procName == "vlc" ? "VLC Media Player" : "Zoom Meeting", procName == "vlc" ? "VLC" : "Zoom"));
            }
            catch { }
        }
        return list;
    }

    internal static List<SoundTrackItem> DiscoverSounds(string? preferredPath = null)
    {
        var paths = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void TryAdd(string? file)
        {
            if (string.IsNullOrWhiteSpace(file) || !File.Exists(file)) return;
            string ext = Path.GetExtension(file);
            if (!AudioExts.Contains(ext, StringComparer.OrdinalIgnoreCase)) return;
            if (seen.Add(file)) paths.Add(file);
        }

        TryAdd(preferredPath);
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (string dir in new[] { Path.Combine(home, "Downloads"), Path.Combine(home, "Music") })
        {
            if (!Directory.Exists(dir)) continue;
            try
            {
                foreach (var file in Directory.EnumerateFiles(dir, "*.*", new EnumerationOptions { IgnoreInaccessible = true, MaxRecursionDepth = 1 }))
                    TryAdd(file);
            }
            catch { }
        }
        var items = paths.Select(p => new SoundTrackItem(Path.GetFileName(p), p)).ToList();
        items.Add(new("Built-in alert pulse", null));
        return items;
    }

    internal static string DefaultPortalHint() =>
        OperatingSystem.IsMacOS() ? "/Applications/Google Chrome.app" :
        OperatingSystem.IsLinux() ? "https://attendance.example.edu" : "";

    internal static void OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")) return;
        try
        {
            if (OperatingSystem.IsMacOS())
                Process.Start(new ProcessStartInfo("open", uri.AbsoluteUri) { UseShellExecute = false });
            else if (OperatingSystem.IsLinux())
                Process.Start(new ProcessStartInfo("xdg-open", uri.AbsoluteUri) { UseShellExecute = false });
            else
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch { }
    }

    internal static async Task<bool> PlayWarningAsync(string? filePath, int volumePercent, CancellationToken ct)
    {
        double gain = AudioSynth.VolumeGain(volumePercent);
        if (gain <= 0) return true;

        string? tempWav = null;
        try
        {
            string targetFile;
            if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
            {
                targetFile = filePath;
            }
            else
            {
                tempWav = Path.Combine(Path.GetTempPath(), $"hannah-alert-{Guid.NewGuid():N}.wav");
                await File.WriteAllBytesAsync(tempWav, AudioSynth.CreateAlertWav(gain), ct).ConfigureAwait(false);
                targetFile = tempWav;
            }

            if (OperatingSystem.IsMacOS())
                return await RunToolAsync("afplay", ["-v", gain.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), targetFile], ct);

            if (OperatingSystem.IsLinux())
            {
                foreach (var (tool, args) in new (string, string[])[]
                {
                    ("paplay", [targetFile]),
                    ("aplay", ["-q", targetFile]),
                    ("ffplay", ["-nodisp", "-autoexit", "-loglevel", "quiet", targetFile]),
                    ("mpv", ["--no-video", "--really-quiet", targetFile])
                })
                {
                    if (await RunToolAsync(tool, args, ct)) return true;
                }
                return false;
            }
            return false;
        }
        finally
        {
            if (tempWav != null && File.Exists(tempWav))
            {
                try { File.Delete(tempWav); } catch { }
            }
        }
    }

    private static bool RunToolSync(string exe, string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var a in args) psi.ArgumentList.Add(a);
            using var proc = Process.Start(psi);
            if (proc == null) return false;
            proc.WaitForExit(5000);
            return proc.ExitCode == 0;
        }
        catch { return false; }
    }

    private static async Task<bool> RunToolAsync(string exe, string[] args, CancellationToken ct)
    {
        try
        {
            var psi = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var a in args) psi.ArgumentList.Add(a);
            using var proc = Process.Start(psi);
            if (proc == null) return false;
            await proc.WaitForExitAsync(ct).ConfigureAwait(false);
            return proc.ExitCode == 0;
        }
        catch { return false; }
    }

}
