using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Hannah;

internal enum ThemeMode { Dark, Light, Leaf }

internal sealed record ThemePalette(
    Color Canvas,
    Color Card,
    Color CardHover,
    Color CardBorder,
    Color CardBorderStrong,
    Color Input,
    Color InputBorder,
    Color Terminal,
    Color PopupBg,
    Color PopupHeaderBg,
    Color PopupItemBg,
    Color PopupItemHover,
    Color PopupItemSelected,
    Color PopupItemBorder,
    Color PopupBorder,
    Color ScrollTrack,
    Color ScrollThumb,
    Color ScrollThumbHover,
    Color ScrimColor,
    double ScrimOpacity,
    Color Primary,
    Color PrimaryHover,
    Color PrimaryInk,
    Color Accent,
    Color AccentSoft,
    Color SecondaryBg,
    Color SecondaryHover,
    Color SecondaryBorder,
    Color DisabledBg,
    Color DisabledFg,
    Color DisabledBorder,
    Color TextPrimary,
    Color TextMuted,
    Color Danger,
    Color DangerHover,
    Color Warn,
    Color Info,
    Color ActiveGreen,
    bool IsDarkTitleBar,
    int CaptionColorRef);

internal static class Theme
{
    private static readonly ThemePalette DarkPalette = new(
        Canvas: Color.FromArgb(10, 20, 18),
        Card: Color.FromArgb(19, 36, 32),
        CardHover: Color.FromArgb(27, 51, 45),
        CardBorder: Color.FromArgb(41, 76, 68),
        CardBorderStrong: Color.FromArgb(62, 112, 100),
        Input: Color.FromArgb(26, 49, 44),
        InputBorder: Color.FromArgb(56, 100, 90),
        Terminal: Color.FromArgb(7, 15, 14),
        PopupBg: Color.FromArgb(22, 27, 34),
        PopupHeaderBg: Color.FromArgb(30, 38, 48),
        PopupItemBg: Color.FromArgb(33, 41, 52),
        PopupItemHover: Color.FromArgb(44, 55, 71),
        PopupItemSelected: Color.FromArgb(29, 59, 46),
        PopupItemBorder: Color.FromArgb(52, 65, 82),
        PopupBorder: Color.FromArgb(140, 232, 155),
        ScrollTrack: Color.FromArgb(26, 33, 42),
        ScrollThumb: Color.FromArgb(74, 90, 110),
        ScrollThumbHover: Color.FromArgb(140, 232, 155),
        ScrimColor: Color.FromArgb(5, 9, 8),
        ScrimOpacity: 0.56,
        Primary: Color.FromArgb(169, 237, 158),
        PrimaryHover: Color.FromArgb(196, 245, 188),
        PrimaryInk: Color.FromArgb(10, 32, 26),
        Accent: Color.FromArgb(169, 237, 158),
        AccentSoft: Color.FromArgb(44, 169, 237, 158),
        SecondaryBg: Color.FromArgb(27, 50, 45),
        SecondaryHover: Color.FromArgb(37, 68, 61),
        SecondaryBorder: Color.FromArgb(60, 106, 95),
        DisabledBg: Color.FromArgb(17, 30, 27),
        DisabledFg: Color.FromArgb(92, 120, 112),
        DisabledBorder: Color.FromArgb(30, 52, 47),
        TextPrimary: Color.FromArgb(242, 248, 245),
        TextMuted: Color.FromArgb(149, 184, 175),
        Danger: Color.FromArgb(220, 68, 68),
        DangerHover: Color.FromArgb(239, 92, 92),
        Warn: Color.FromArgb(251, 191, 36),
        Info: Color.FromArgb(56, 189, 248),
        ActiveGreen: Color.FromArgb(34, 197, 94),
        IsDarkTitleBar: true,
        CaptionColorRef: 0x0012140A);

    private static readonly ThemePalette LightPalette = new(
        Canvas: Color.FromArgb(233, 240, 237),
        Card: Color.FromArgb(255, 255, 255),
        CardHover: Color.FromArgb(240, 247, 244),
        CardBorder: Color.FromArgb(190, 210, 201),
        CardBorderStrong: Color.FromArgb(140, 174, 160),
        Input: Color.FromArgb(243, 248, 246),
        InputBorder: Color.FromArgb(162, 190, 178),
        Terminal: Color.FromArgb(247, 250, 249),
        PopupBg: Color.FromArgb(237, 242, 247),
        PopupHeaderBg: Color.FromArgb(220, 229, 238),
        PopupItemBg: Color.FromArgb(255, 255, 255),
        PopupItemHover: Color.FromArgb(227, 240, 234),
        PopupItemSelected: Color.FromArgb(215, 239, 226),
        PopupItemBorder: Color.FromArgb(194, 209, 220),
        PopupBorder: Color.FromArgb(20, 83, 69),
        ScrollTrack: Color.FromArgb(221, 229, 238),
        ScrollThumb: Color.FromArgb(148, 163, 184),
        ScrollThumbHover: Color.FromArgb(20, 83, 69),
        ScrimColor: Color.FromArgb(11, 26, 22),
        ScrimOpacity: 0.26,
        Primary: Color.FromArgb(20, 83, 69),
        PrimaryHover: Color.FromArgb(28, 108, 90),
        PrimaryInk: Color.FromArgb(255, 255, 255),
        Accent: Color.FromArgb(20, 102, 82),
        AccentSoft: Color.FromArgb(28, 20, 102, 82),
        SecondaryBg: Color.FromArgb(239, 245, 242),
        SecondaryHover: Color.FromArgb(225, 237, 231),
        SecondaryBorder: Color.FromArgb(166, 194, 182),
        DisabledBg: Color.FromArgb(234, 240, 237),
        DisabledFg: Color.FromArgb(145, 166, 159),
        DisabledBorder: Color.FromArgb(208, 222, 216),
        TextPrimary: Color.FromArgb(15, 36, 31),
        TextMuted: Color.FromArgb(78, 110, 102),
        Danger: Color.FromArgb(208, 52, 52),
        DangerHover: Color.FromArgb(226, 72, 72),
        Warn: Color.FromArgb(180, 105, 12),
        Info: Color.FromArgb(14, 116, 144),
        ActiveGreen: Color.FromArgb(22, 163, 74),
        IsDarkTitleBar: false,
        CaptionColorRef: 0x00EDF0E9);

    private static readonly ThemePalette LeafPalette = new(
        Canvas: Color.FromArgb(18, 44, 30),
        Card: Color.FromArgb(27, 62, 43),
        CardHover: Color.FromArgb(36, 79, 55),
        CardBorder: Color.FromArgb(58, 114, 82),
        CardBorderStrong: Color.FromArgb(92, 166, 122),
        Input: Color.FromArgb(22, 50, 35),
        InputBorder: Color.FromArgb(70, 134, 96),
        Terminal: Color.FromArgb(13, 32, 22),
        PopupBg: Color.FromArgb(21, 49, 34),
        PopupHeaderBg: Color.FromArgb(29, 66, 46),
        PopupItemBg: Color.FromArgb(32, 72, 50),
        PopupItemHover: Color.FromArgb(43, 94, 66),
        PopupItemSelected: Color.FromArgb(50, 110, 74),
        PopupItemBorder: Color.FromArgb(68, 128, 92),
        PopupBorder: Color.FromArgb(148, 238, 168),
        ScrollTrack: Color.FromArgb(24, 55, 38),
        ScrollThumb: Color.FromArgb(78, 136, 102),
        ScrollThumbHover: Color.FromArgb(148, 238, 168),
        ScrimColor: Color.FromArgb(7, 19, 13),
        ScrimOpacity: 0.48,
        Primary: Color.FromArgb(134, 239, 172),
        PrimaryHover: Color.FromArgb(167, 246, 196),
        PrimaryInk: Color.FromArgb(10, 34, 21),
        Accent: Color.FromArgb(134, 239, 172),
        AccentSoft: Color.FromArgb(40, 134, 239, 172),
        SecondaryBg: Color.FromArgb(33, 74, 52),
        SecondaryHover: Color.FromArgb(45, 94, 68),
        SecondaryBorder: Color.FromArgb(74, 140, 102),
        DisabledBg: Color.FromArgb(20, 46, 32),
        DisabledFg: Color.FromArgb(102, 145, 120),
        DisabledBorder: Color.FromArgb(42, 82, 60),
        TextPrimary: Color.FromArgb(238, 252, 243),
        TextMuted: Color.FromArgb(160, 210, 180),
        Danger: Color.FromArgb(224, 72, 72),
        DangerHover: Color.FromArgb(242, 96, 96),
        Warn: Color.FromArgb(251, 191, 36),
        Info: Color.FromArgb(74, 222, 198),
        ActiveGreen: Color.FromArgb(52, 211, 153),
        IsDarkTitleBar: true,
        CaptionColorRef: 0x001E2C12);

    private static ThemeMode mode = ThemeMode.Dark;

    internal static ThemeMode Mode
    {
        get => mode;
        set
        {
            mode = value;
            Current = value switch
            {
                ThemeMode.Light => LightPalette,
                ThemeMode.Leaf => LeafPalette,
                _ => DarkPalette
            };
        }
    }

    internal static ThemePalette Current { get; private set; } = DarkPalette;

    internal static int Scale(int px, int dpi) => (int)Math.Round(px * Math.Max(96, dpi) / 96.0);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int value, int size);

    /// <summary>Updates Windows 11 title bar dark mode and caption tint to match the active theme.</summary>
    internal static void ApplyTitleBar(nint hwnd)
    {
        if (hwnd == 0) return;
        try
        {
            int dark = Current.IsDarkTitleBar ? 1 : 0;
            _ = DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
            int captionColor = Current.CaptionColorRef;
            _ = DwmSetWindowAttribute(hwnd, 35, ref captionColor, sizeof(int));
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or COMException)
        {
            // Ignore on Windows builds without caption color attribute support.
        }
    }

    /// <summary>Applies smooth Windows 11 rounded corners to floating dropdown windows when supported.</summary>
    internal static void ApplyRoundedCorners(nint hwnd)
    {
        if (hwnd == 0) return;
        try
        {
            int round = 2; // DWMWCP_ROUND
            _ = DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or COMException)
        {
            // Ignore on Windows builds without corner preference support.
        }
    }

    internal static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Max(1f, Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height)));
        var arc = new RectangleF(bounds.Location, new SizeF(d, d));
        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal sealed class BufferedTableLayoutPanel : TableLayoutPanel
{
    internal BufferedTableLayoutPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
    }
}

internal sealed class BufferedFlowLayoutPanel : FlowLayoutPanel
{
    internal BufferedFlowLayoutPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
    }
}
