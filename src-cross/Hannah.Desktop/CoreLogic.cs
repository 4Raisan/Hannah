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
