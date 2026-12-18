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
