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

internal enum CardSurface { Card, Input, Terminal }

/// <summary>Rounded container card tracking the active theme palette.</summary>
internal sealed class CardPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal CardSurface Surface { get; set; } = CardSurface.Card;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal float CornerRadius { get; set; } = 11f;

    public CardPanel()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    private Color FillColor => Surface switch
    {
        CardSurface.Input => Theme.Current.Input,
        CardSurface.Terminal => Theme.Current.Terminal,
        _ => Theme.Current.Card
    };

    private Color StrokeColor => Surface == CardSurface.Input ? Theme.Current.InputBorder : Theme.Current.CardBorder;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Current.Canvas);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 2), Math.Max(1, Height - 2));
        using var path = Theme.RoundedRect(rect, CornerRadius);
        using var fill = new SolidBrush(FillColor);
        using var border = new Pen(StrokeColor, 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);
        base.OnPaint(e);
    }
}

internal enum ButtonKind
{
    Primary,
    Secondary,
    Danger,
    Subtle,
    CopyIcon,
    CollapseIcon,
    ThemeDark,
    ThemeLight,
    ThemeLeaf
}

/// <summary>Modern rounded button supporting vector icons, theme pills, and native UIA Button semantics.</summary>
internal sealed class ModernButton : Button
{
    private readonly System.Windows.Forms.Timer copiedTimer = new() { Interval = 1200 };
    private bool hovered;
    private bool pressed;
    private bool showCopiedCheck;
    private bool selected;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal ButtonKind Kind { get; set; } = ButtonKind.Secondary;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Selected
    {
        get => selected;
        set { if (selected != value) { selected = value; Invalidate(); } }
    }

    public ModernButton()
    {
        DoubleBuffered = true;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        copiedTimer.Tick += (_, _) =>
        {
            copiedTimer.Stop();
            showCopiedCheck = false;
            Invalidate();
        };
    }

    internal void ShowCopied()
    {
        showCopiedCheck = true;
        copiedTimer.Stop();
        copiedTimer.Start();
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Parent?.BackColor ?? Theme.Current.Card);

        var (bg, fg, border) = ResolveColors();
        var rect = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 2), Math.Max(1, Height - 2));
        using var path = Theme.RoundedRect(rect, 8f);
        using var fill = new SolidBrush(bg);
        using var pen = new Pen(border, selected ? 1.5f : 1f);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);

        if (Focused)
        {
            var focusRect = new RectangleF(2.5f, 2.5f, Math.Max(1, Width - 6), Math.Max(1, Height - 6));
            using var focusPath = Theme.RoundedRect(focusRect, 6f);
            using var focusPen = new Pen(Color.FromArgb(140, Theme.Current.Accent), 1f);
            g.DrawPath(focusPen, focusPath);
        }

        switch (Kind)
        {
            case ButtonKind.CopyIcon:
                DrawCopyIcon(g, fg, bg);
                return;
            case ButtonKind.CollapseIcon:
                DrawCollapseIcon(g, fg);
                return;
            case ButtonKind.ThemeDark:
                DrawMoonIcon(g, fg, bg);
                return;
            case ButtonKind.ThemeLight:
                DrawSunIcon(g, fg);
                return;
            case ButtonKind.ThemeLeaf:
                DrawLeafIcon(g, fg);
                return;
        }

        TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private void DrawCopyIcon(Graphics g, Color fg, Color bg)
    {
        float cx = Width / 2f;
        float cy = Height / 2f;
        if (showCopiedCheck)
        {
            using var checkPen = new Pen(Theme.Current.Accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.DrawLines(checkPen, [
                new PointF(cx - 5.5f, cy + 0.5f),
                new PointF(cx - 1.5f, cy + 4.5f),
                new PointF(cx + 6f, cy - 4f)
            ]);
            return;
        }
        using var pen = new Pen(fg, 1.5f) { LineJoin = LineJoin.Round };
        var back = new RectangleF(cx - 2.5f, cy - 6f, 8.5f, 9.5f);
        using var backPath = Theme.RoundedRect(back, 1.5f);
        g.DrawPath(pen, backPath);

        var front = new RectangleF(cx - 6f, cy - 2.5f, 8.5f, 9.5f);
        using var frontPath = Theme.RoundedRect(front, 1.5f);
        using var mask = new SolidBrush(bg);
        g.FillPath(mask, frontPath);
        g.DrawPath(pen, frontPath);
    }

    private void DrawCollapseIcon(Graphics g, Color fg)
    {
        float cx = Width / 2f;
        float cy = Height / 2f;
        using var pen = new Pen(fg, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pen, [new PointF(cx + 4.5f, cy - 4.5f), new PointF(cx, cy), new PointF(cx + 4.5f, cy + 4.5f)]);
        g.DrawLines(pen, [new PointF(cx - 0.5f, cy - 4.5f), new PointF(cx - 5f, cy), new PointF(cx - 0.5f, cy + 4.5f)]);
    }

    private void DrawMoonIcon(Graphics g, Color fg, Color bg)
    {
        float cx = Width / 2f;
        float cy = Height / 2f;
        using var moon = new SolidBrush(fg);
        using var cutout = new SolidBrush(bg);
        g.FillEllipse(moon, cx - 5.5f, cy - 5.5f, 11f, 11f);
        g.FillEllipse(cutout, cx - 1.5f, cy - 7f, 9.5f, 9.5f);
    }

    private void DrawSunIcon(Graphics g, Color fg)
    {
        float cx = Width / 2f;
        float cy = Height / 2f;
        using var core = new SolidBrush(fg);
        using var ray = new Pen(fg, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.FillEllipse(core, cx - 3.2f, cy - 3.2f, 6.4f, 6.4f);
        for (int i = 0; i < 8; i++)
        {
            double angle = i * Math.PI / 4.0;
            float x1 = cx + (float)(Math.Cos(angle) * 5.2);
            float y1 = cy + (float)(Math.Sin(angle) * 5.2);
            float x2 = cx + (float)(Math.Cos(angle) * 7.2);
            float y2 = cy + (float)(Math.Sin(angle) * 7.2);
            g.DrawLine(ray, x1, y1, x2, y2);
        }
    }

    private void DrawLeafIcon(Graphics g, Color fg)
    {
        float cx = Width / 2f;
        float cy = Height / 2f;
        using var path = new GraphicsPath();
        path.AddBezier(
            new PointF(cx - 5.5f, cy + 4.5f),
            new PointF(cx - 6.5f, cy - 4.5f),
            new PointF(cx + 1.5f, cy - 6.5f),
            new PointF(cx + 6f, cy - 5.5f));
        path.AddBezier(
            new PointF(cx + 6f, cy - 5.5f),
            new PointF(cx + 6.5f, cy + 1.5f),
            new PointF(cx + 2f, cy + 6f),
            new PointF(cx - 5.5f, cy + 4.5f));
        path.CloseFigure();

        Color leafColor = selected ? fg : Color.FromArgb(46, 168, 96);
        using var pen = new Pen(leafColor, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var fill = new SolidBrush(Color.FromArgb(selected ? 90 : 50, leafColor));
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
        g.DrawLine(pen, cx - 6f, cy + 5.5f, cx + 2.5f, cy - 2f);
    }

    private (Color Bg, Color Fg, Color Border) ResolveColors()
    {
        var p = Theme.Current;
        if (!Enabled)
            return (p.DisabledBg, p.DisabledFg, p.DisabledBorder);

        if (Kind is ButtonKind.ThemeDark or ButtonKind.ThemeLight or ButtonKind.ThemeLeaf)
        {
            if (selected)
                return (p.Primary, p.PrimaryInk, p.Primary);
            return (hovered ? p.SecondaryHover : p.Card, p.TextMuted, hovered ? p.Accent : p.CardBorder);
        }

        if (Kind is ButtonKind.Secondary or ButtonKind.Subtle && selected)
            return (pressed ? p.CardBorder : hovered ? p.SecondaryHover : p.SecondaryBg, p.Accent, p.Accent);

        return Kind switch
        {
            ButtonKind.Primary => (
                pressed ? p.Primary : hovered ? p.PrimaryHover : p.Primary,
                p.PrimaryInk,
                p.Primary),
            ButtonKind.Danger => (
                pressed ? p.Danger : hovered ? p.DangerHover : p.Danger,
                Color.White,
                p.Danger),
            ButtonKind.Subtle or ButtonKind.CopyIcon or ButtonKind.CollapseIcon => (
                pressed ? p.CardBorder : hovered ? p.SecondaryHover : p.SecondaryBg,
                p.TextPrimary,
                hovered ? p.Accent : p.SecondaryBorder),
            _ => (
                pressed ? p.CardBorder : hovered ? p.SecondaryHover : p.SecondaryBg,
                p.TextPrimary,
                hovered ? p.Accent : p.SecondaryBorder)
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) copiedTimer.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class ActivityLogRail : Button
{
    private bool hovered;
    private bool hasUnread;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool HasUnread
    {
        get => hasUnread;
        set { if (hasUnread != value) { hasUnread = value; Invalidate(); } }
    }

    public ActivityLogRail()
    {
        DoubleBuffered = true;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
    }

    protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var p = Theme.Current;
        g.Clear(Parent?.BackColor ?? p.Canvas);

        var rect = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 2), Math.Max(1, Height - 2));
        using var path = Theme.RoundedRect(rect, 11f);
        using var fill = new SolidBrush(hovered ? p.CardHover : p.Card);
        using var border = new Pen(hovered ? p.Accent : p.CardBorder, 1f);
        g.FillPath(fill, path);
        g.DrawPath(border, path);

        float cx = Width / 2f;
        float topY = 22f;
        using var chev = new Pen(p.Accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(chev, [new PointF(cx - 5f, topY - 4f), new PointF(cx - 1f, topY), new PointF(cx - 5f, topY + 4f)]);
        g.DrawLines(chev, [new PointF(cx + 0.5f, topY - 4f), new PointF(cx + 4.5f, topY), new PointF(cx + 0.5f, topY + 4f)]);

        if (hasUnread)
        {
            using var dot = new SolidBrush(p.Warn);
            g.FillEllipse(dot, cx - 4f, topY + 13f, 8f, 8f);
        }

        using var labelFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        using var labelBrush = new SolidBrush(hovered ? p.TextPrimary : p.TextMuted);
        var state = g.Save();
        g.TranslateTransform(cx, Height / 2f + 16f);
        g.RotateTransform(-90f);
        var sz = g.MeasureString("Activity log", labelFont);
        g.DrawString("Activity log", labelFont, labelBrush, -sz.Width / 2f, -sz.Height / 2f);
        g.Restore(state);
    }
}

/// <summary>Compact colored status pill in the top header.</summary>
internal sealed class StatusPill : Control
{
    private Color dotColor = Theme.Current.TextMuted;
    private string label = "Idle";
    private bool useDefaultMuted = true;

    public StatusPill()
    {
        DoubleBuffered = true;
        AccessibleName = "Hannah status";
        Size = new Size(116, 28);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    internal void SetState(string text, Color? dot = null)
    {
        bool muted = dot == null;
        Color resolved = dot ?? Theme.Current.TextMuted;
        if (label == text && useDefaultMuted == muted && dotColor == resolved) return;
        label = text;
        useDefaultMuted = muted;
        dotColor = resolved;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var p = Theme.Current;
        g.Clear(Parent?.BackColor ?? p.Canvas);

        var rect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
        using var path = Theme.RoundedRect(rect, (Height - 2f) / 2f);
        using var fill = new SolidBrush(p.Card);
        using var border = new Pen(p.CardBorder, 1f);
        g.FillPath(fill, path);
        g.DrawPath(border, path);

        float dotSize = Math.Max(7f, Height * 0.27f);
        Color activeDot = useDefaultMuted ? p.TextMuted : dotColor;
        using var dotBrush = new SolidBrush(activeDot);
        g.FillEllipse(dotBrush, Height * 0.36f, (Height - dotSize) / 2f, dotSize, dotSize);

        using var font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        int textLeft = (int)(Height * 0.72f);
        TextRenderer.DrawText(g, label, font, new Rectangle(textLeft, 0, Math.Max(20, Width - textLeft - 8), Height), p.TextPrimary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }
}
