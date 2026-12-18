using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Hannah.Desktop;

internal enum ThemeMode { Dark, Light, Leaf }

internal sealed record ThemePalette(
    string CanvasHex,
    string CardHex,
    string CardBorderHex,
    string InputHex,
    string InputBorderHex,
    string TerminalHex,
    string PrimaryHex,
    string PrimaryInkHex,
    string AccentHex,
    string SecondaryHex,
    string SecondaryBorderHex,
    string TextPrimaryHex,
    string TextMutedHex,
    string DangerHex,
    string WarnHex,
    string ActiveGreenHex);

internal static class Themes
{
    internal static readonly ThemePalette Dark = new(
        CanvasHex: "#0A1412",
        CardHex: "#132420",
        CardBorderHex: "#294C44",
        InputHex: "#1A312C",
        InputBorderHex: "#38645A",
        TerminalHex: "#070F0E",
        PrimaryHex: "#A9ED9E",
        PrimaryInkHex: "#0A201A",
        AccentHex: "#A9ED9E",
        SecondaryHex: "#1B322D",
        SecondaryBorderHex: "#3C6A5F",
        TextPrimaryHex: "#F2F8F5",
        TextMutedHex: "#95B8AF",
        DangerHex: "#DC4444",
        WarnHex: "#FBBF24",
        ActiveGreenHex: "#22C55E");

    internal static readonly ThemePalette Light = new(
        CanvasHex: "#E9F0ED",
        CardHex: "#FFFFFF",
        CardBorderHex: "#BED2C9",
        InputHex: "#F3F8F6",
        InputBorderHex: "#A2BEB2",
        TerminalHex: "#F7FAF9",
        PrimaryHex: "#145345",
        PrimaryInkHex: "#FFFFFF",
        AccentHex: "#146652",
        SecondaryHex: "#EFF5F2",
        SecondaryBorderHex: "#A6C2B6",
        TextPrimaryHex: "#0F241F",
        TextMutedHex: "#4E6E66",
        DangerHex: "#D03434",
        WarnHex: "#B4690C",
        ActiveGreenHex: "#16A34A");

    internal static readonly ThemePalette Forest = new(
        CanvasHex: "#122C1E",
        CardHex: "#1B3E2B",
        CardBorderHex: "#3A7252",
        InputHex: "#163223",
        InputBorderHex: "#468660",
        TerminalHex: "#0D2016",
        PrimaryHex: "#86EFAC",
        PrimaryInkHex: "#0A2215",
        AccentHex: "#86EFAC",
        SecondaryHex: "#214A34",
        SecondaryBorderHex: "#4A8C66",
        TextPrimaryHex: "#EEFCF3",
        TextMutedHex: "#A0D2B4",
        DangerHex: "#E04848",
        WarnHex: "#FBBF24",
        ActiveGreenHex: "#34D399");

    internal static ThemePalette Get(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => Light,
        ThemeMode.Leaf => Forest,
        _ => Dark
    };
}

internal static partial class RecognitionParser
{
    private static readonly Regex LabelMatch = new(@"\b(OTP|Verification)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static string? ExtractCode(IReadOnlyList<string> lines, string label, int digits)
    {
        var matches = new List<string>();
        for (int i = 0; i < lines.Count; i++)
        {
            var match = Regex.Match(lines[i], $@"\b{Regex.Escape(label)}\b", RegexOptions.IgnoreCase);
            if (!match.Success) continue;

            string sameLine = NormalizeDigits(lines[i][(match.Index + match.Length)..]);
            AddDigitMatches(sameLine, digits, matches);

            if (i + 1 < lines.Count && !LabelMatch.IsMatch(lines[i + 1]))
            {
                string nextLine = NormalizeDigits(lines[i + 1]);
                AddDigitMatches(nextLine, digits, matches);
            }
        }
        return matches.Count == 1 ? matches[0] : null;
    }

    private static string NormalizeDigits(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (char ch in input)
        {
            sb.Append(ch switch
            {
                'ø' or 'Ø' => '0',
                'o' or 'O' => '0',
                _ => ch
            });
        }
        return sb.ToString();
    }

    private static void AddDigitMatches(string text, int digits, List<string> target)
    {
        // Collapse spaces only between digits (e.g. "0 9 4 6" -> "0946")
        string collapsed = Regex.Replace(text, @"(?<=\d)\s+(?=\d)", "");
        foreach (Match m in Regex.Matches(collapsed, $@"(?<!\d)\d{{{digits}}}(?!\d)"))
        {
            if (!target.Contains(m.Value))
                target.Add(m.Value);
        }
    }
}

internal sealed class PinTracker
{
    private string? baseline;
    private string? candidate;
    private int stableCount;
    private TimeSpan? rolloverAt;
    private TimeSpan lastSeen = TimeSpan.MinValue;

    internal void Observe(string? pin, TimeSpan at)
    {
        if (string.IsNullOrEmpty(pin))
        {
            Reset();
            return;
        }
        lastSeen = at;
        if (baseline == null)
        {
            baseline = pin;
            return;
        }
        if (pin == baseline && rolloverAt == null)
            return;

        if (candidate != pin)
        {
            candidate = pin;
            stableCount = 1;
            rolloverAt = at;
            return;
        }
        stableCount++;
    }

    internal string? Fresh(TimeSpan at)
    {
        if (candidate == null || rolloverAt == null) return null;
        if (stableCount < 2) return null;
        if (at - lastSeen > TimeSpan.FromMilliseconds(750)) return null;
        if (at - rolloverAt.Value > TimeSpan.FromSeconds(3)) return null;
        return candidate;
    }

    internal void Reset()
    {
        baseline = null;
        candidate = null;
        stableCount = 0;
        rolloverAt = null;
        lastSeen = TimeSpan.MinValue;
    }
}

internal sealed record HannahSettings(
    string? WarningSound,
    int WarningVolume,
    string? PortalLocation,
    bool ActivityLogExpanded,
    ThemeMode Theme);

internal sealed record CaptureSourceItem(string Id, string Title, string Kind, string? Resolution = null)
{
    public override string ToString() => string.IsNullOrEmpty(Resolution) ? $"{Kind} · {Title}" : $"{Kind} · {Title} ({Resolution})";
}

internal sealed record SoundTrackItem(string Name, string? FilePath)
{
    public override string ToString() => Name;
}

internal static class DesktopConfig
{
    internal static string AppDataDir
    {
        get
        {
            if (OperatingSystem.IsMacOS())
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return Path.Combine(home, "Library", "Application Support", "Hannah");
            }
            if (OperatingSystem.IsLinux())
            {
                string? xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
                string baseDir = !string.IsNullOrWhiteSpace(xdg)
                    ? xdg
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
                return Path.Combine(baseDir, "hannah");
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hannah");
        }
    }

    internal static string DefaultSettingsPath => Path.Combine(AppDataDir, "settings.txt");
    internal static string DefaultLogPath => Path.Combine(AppDataDir, "activity-log.txt");

    internal static HannahSettings LoadSettings(string? path = null)
    {
        string target = path ?? DefaultSettingsPath;
        string? sound = null;
        int volume = 100;
        string? portal = null;
        bool expanded = false;
        ThemeMode theme = ThemeMode.Dark;
        try
        {
            if (!File.Exists(target)) return new(sound, volume, portal, expanded, theme);
            foreach (var raw in File.ReadAllLines(target))
            {
                string line = raw.Trim();
                if (line.StartsWith("WarningSound=", StringComparison.OrdinalIgnoreCase))
                {
                    string val = line["WarningSound=".Length..].Trim();
                    sound = val.Equals("BUILTIN", StringComparison.OrdinalIgnoreCase) ? "" : (File.Exists(val) ? val : null);
                }
                else if (line.StartsWith("WarningVolume=", StringComparison.OrdinalIgnoreCase) &&
                         int.TryParse(line["WarningVolume=".Length..].Trim(), out int vol))
                {
                    volume = Math.Clamp(vol, 0, 100);
                }
                else if (line.StartsWith("AttendOnLocation=", StringComparison.OrdinalIgnoreCase))
                {
                    string val = line["AttendOnLocation=".Length..].Trim();
                    if (!string.IsNullOrWhiteSpace(val)) portal = val;
                }
                else if (line.StartsWith("PortalLocation=", StringComparison.OrdinalIgnoreCase))
                {
                    string val = line["PortalLocation=".Length..].Trim();
                    if (!string.IsNullOrWhiteSpace(val)) portal = val;
                }
                else if (line.StartsWith("ActivityLogExpanded=", StringComparison.OrdinalIgnoreCase) &&
                         bool.TryParse(line["ActivityLogExpanded=".Length..].Trim(), out bool exp))
                {
                    expanded = exp;
                }
                else if (line.StartsWith("Theme=", StringComparison.OrdinalIgnoreCase) &&
                         Enum.TryParse<ThemeMode>(line["Theme=".Length..].Trim(), ignoreCase: true, out var parsedTheme))
                {
                    theme = parsedTheme;
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return new(sound, volume, portal, expanded, theme);
    }

    internal static void SaveSettings(HannahSettings settings, string? path = null)
    {
        string target = path ?? DefaultSettingsPath;
        try
        {
            string? dir = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var lines = new List<string>
            {
                $"WarningSound={(settings.WarningSound is "" ? "BUILTIN" : settings.WarningSound ?? "")}",
                $"WarningVolume={Math.Clamp(settings.WarningVolume, 0, 100)}",
                $"PortalLocation={settings.PortalLocation ?? ""}",
                $"ActivityLogExpanded={(settings.ActivityLogExpanded ? "true" : "false")}",
                $"Theme={settings.Theme}"
            };
            File.WriteAllLines(target, lines);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }
}

internal sealed class ActivityLogStore
{
    private readonly object sync = new();
    private readonly string path;
    internal event Action<string>? EntryAdded;

    internal ActivityLogStore(string? customPath = null) => path = customPath ?? DesktopConfig.DefaultLogPath;

    internal List<string> LoadRecent(int maxLines = 80)
    {
        lock (sync)
        {
            try
            {
                if (!File.Exists(path)) return [];
                return File.ReadAllLines(path).TakeLast(Math.Max(1, maxLines)).ToList();
            }
            catch { return []; }
        }
    }

    internal void Record(string message, string level = "INFO")
    {
        string clean = (message ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (clean.Length == 0) return;
        string entry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {clean}";
        lock (sync)
        {
            try
            {
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(path, entry + Environment.NewLine);
            }
            catch { }
        }
        EntryAdded?.Invoke(entry);
    }

    internal void Clear()
    {
        lock (sync)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { }
        }
    }
}

internal static class AudioSynth
{
    internal static double VolumeGain(int volumePercent)
    {
        int clamped = Math.Clamp(volumePercent, 0, 100);
        return clamped == 0 ? 0.0 : Math.Pow(clamped / 100.0, 1.5);
    }

    internal static void ScalePcm16(byte[] pcm, int length, double gain)
    {
        if (gain >= 0.999) return;
        int end = Math.Min(length, pcm.Length) & ~1;
        for (int i = 0; i < end; i += 2)
        {
            short sample = BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i, 2));
            short scaled = (short)Math.Clamp((int)Math.Round(sample * gain), short.MinValue, short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i, 2), scaled);
        }
    }

    internal static byte[] CreateAlertWav(double gain)
    {
        const int rate = 22050;
        const int samples = rate * 2;
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms, Encoding.ASCII, leaveOpen: true);
        bw.Write("RIFF"u8); bw.Write(36 + samples * 2); bw.Write("WAVEfmt "u8);
        bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(rate);
        bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
        bw.Write("data"u8); bw.Write(samples * 2);
        for (int i = 0; i < samples; i++)
        {
            double t = i / (double)rate % 1.0;
            double env = Math.Min(1.0, t * 80.0) * Math.Exp(-4.0 * t);
            double wave = Math.Sin(2 * Math.PI * 82 * t) + 0.55 * Math.Sin(2 * Math.PI * 164 * t) + 0.30 * Math.Sin(2 * Math.PI * 330 * t);
            short val = (short)Math.Clamp((int)Math.Round(16000 * gain * env * wave), short.MinValue, short.MaxValue);
            bw.Write(val);
        }
        bw.Flush();
        return ms.ToArray();
    }
}

internal static class ReleaseChecker
{
    internal const string RepoUrl = "https://github.com/4Raisan/Hannah";
    internal const string LatestApiUrl = "https://api.github.com/repos/4Raisan/Hannah/releases/latest";

    internal static Version CurrentVersion =>
        typeof(ReleaseChecker).Assembly.GetName().Version is { } v
            ? new Version(v.Major, v.Minor, Math.Max(0, v.Build))
            : new Version(1, 2, 0);

    internal static string CurrentVersionLabel =>
        $"v{CurrentVersion.Major}.{CurrentVersion.Minor}.{CurrentVersion.Build}";

    internal static bool TryParseReleaseTag(string tag, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(tag)) return false;
        string cleaned = tag.Trim().TrimStart('v', 'V');
        int dash = cleaned.IndexOf('-');
        if (dash > 0) cleaned = cleaned[..dash];
        if (!Version.TryParse(cleaned, out var parsed)) return false;
        version = new Version(parsed.Major, parsed.Minor, Math.Max(0, parsed.Build));
        return true;
    }

    internal static async Task<(string Tag, string Url)?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"Hannah/{CurrentVersion.Major}.{CurrentVersion.Minor}.{CurrentVersion.Build}");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            using var resp = await client.GetAsync(LatestApiUrl, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;

            await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
            var root = doc.RootElement;
            if (root.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) return null;
            if (root.TryGetProperty("prerelease", out var p) && p.ValueKind == JsonValueKind.True) return null;

            string? tag = root.TryGetProperty("tag_name", out var t) ? t.GetString()?.Trim() : null;
            string? url = root.TryGetProperty("html_url", out var u) ? u.GetString()?.Trim() : null;
            if (string.IsNullOrWhiteSpace(tag) || !TryParseReleaseTag(tag, out var remote) || remote <= CurrentVersion)
                return null;

            string safeUrl = !string.IsNullOrWhiteSpace(url) && url.StartsWith(RepoUrl, StringComparison.OrdinalIgnoreCase)
                ? url
                : $"{RepoUrl}/releases/latest";
            string label = tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag : "v" + tag;
            return (label, safeUrl);
        }
        catch
        {
            return null;
        }
    }
}
