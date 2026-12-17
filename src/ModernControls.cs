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

/// <summary>Modern pill slider exposing Slider accessibility semantics.</summary>
internal sealed class ModernSlider : Control
{
    private int currentValue = 100;
    private int dragStartValue = 100;
    private int dpi = 96;
    private bool dragging;
    private bool hovered;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal int Minimum { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal int Maximum { get; set; } = 100;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal int Value
    {
        get => currentValue;
        set
        {
            int clamped = Math.Clamp(value, Minimum, Maximum);
            if (clamped == currentValue) return;
            currentValue = clamped;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    internal event EventHandler? ValueChanged;
    internal event EventHandler? ValueCommitted;

    public ModernSlider()
    {
        DoubleBuffered = true;
        TabStop = true;
        AccessibleRole = AccessibleRole.Slider;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    internal void SetScale(int targetDpi) { dpi = targetDpi; Invalidate(); }

    private int Pad => Theme.Scale(10, dpi);

    protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !Enabled) return;
        Focus();
        dragging = true;
        dragStartValue = currentValue;
        UpdateFromX(e.X);
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragging) UpdateFromX(e.X);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (dragging)
        {
            dragging = false;
            Invalidate();
            if (currentValue != dragStartValue) ValueCommitted?.Invoke(this, EventArgs.Empty);
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (!Enabled) return;
        int prev = currentValue;
        Value += e.Delta > 0 ? 5 : -5;
        if (currentValue != prev) ValueCommitted?.Invoke(this, EventArgs.Empty);
        base.OnMouseWheel(e);
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Home or Keys.End || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!Enabled) return;
        int prev = currentValue;
        switch (e.KeyCode)
        {
            case Keys.Left: Value -= 5; break;
            case Keys.Right: Value += 5; break;
            case Keys.Home: Value = Minimum; break;
            case Keys.End: Value = Maximum; break;
            default: base.OnKeyDown(e); return;
        }
        if (currentValue != prev) ValueCommitted?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }

    private void UpdateFromX(int x)
    {
        int span = Math.Max(1, Width - Pad * 2);
        double ratio = Math.Clamp((x - Pad) / (double)span, 0.0, 1.0);
        Value = Minimum + (int)Math.Round(ratio * (Maximum - Minimum));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var p = Theme.Current;
        g.Clear(Parent?.BackColor ?? p.Card);

        float trackH = Math.Max(5f, Theme.Scale(6, dpi));
        float trackY = (Height - trackH) / 2f;
        float trackW = Math.Max(10f, Width - Pad * 2f);
        using var trackPath = Theme.RoundedRect(new RectangleF(Pad, trackY, trackW, trackH), trackH / 2f);
        using var trackBrush = new SolidBrush(p.CardBorderStrong);
        g.FillPath(trackBrush, trackPath);

        double ratio = Maximum > Minimum ? (currentValue - Minimum) / (double)(Maximum - Minimum) : 0;
        float fillW = Math.Max(trackH, (float)(trackW * ratio));
        if (currentValue > Minimum)
        {
            using var fillPath = Theme.RoundedRect(new RectangleF(Pad, trackY, fillW, trackH), trackH / 2f);
            using var fillBrush = new SolidBrush(p.Accent);
            g.FillPath(fillBrush, fillPath);
        }

        float thumbX = Pad + (float)(trackW * ratio);
        float thumbR = Theme.Scale(dragging || hovered ? 8 : 7, dpi);
        if (Focused || dragging || hovered)
        {
            float haloR = thumbR + 3.5f;
            using var halo = new SolidBrush(Color.FromArgb(52, p.Accent));
            g.FillEllipse(halo, thumbX - haloR, Height / 2f - haloR, haloR * 2f, haloR * 2f);
        }
        using var thumbBrush = new SolidBrush(p.Card);
        using var thumbRing = new Pen(p.Accent, 2.2f);
        g.FillEllipse(thumbBrush, thumbX - thumbR, Height / 2f - thumbR, thumbR * 2f, thumbR * 2f);
        g.DrawEllipse(thumbRing, thumbX - thumbR, Height / 2f - thumbR, thumbR * 2f, thumbR * 2f);
    }
}

/// <summary>Click-through dimming overlay shown over the parent window while a dropdown popup is open.</summary>
internal static class PopupScrim
{
    private static ScrimForm? scrim;
    private static object? activeToken;

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    internal static void ShowOver(Form? ownerForm, object ownerToken)
    {
        if (ownerForm == null || ownerForm.IsDisposed || !ownerForm.Visible) return;
        Rectangle bounds = ownerForm.RectangleToScreen(ownerForm.ClientRectangle);
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        if (scrim == null || scrim.IsDisposed) scrim = new ScrimForm();
        activeToken = ownerToken;
        scrim.BackColor = Theme.Current.ScrimColor;
        scrim.Opacity = Theme.Current.ScrimOpacity;
        scrim.Bounds = bounds;
        if (!ReferenceEquals(scrim.Owner, ownerForm)) scrim.Owner = ownerForm;
        if (!scrim.Visible) scrim.Show();
        SetWindowPos(scrim.Handle, 0, bounds.Left, bounds.Top, bounds.Width, bounds.Height, 0x0010 | 0x0040);
    }

    internal static void Hide(object ownerToken)
    {
        if (!ReferenceEquals(activeToken, ownerToken)) return;
        HideAll();
    }

    internal static void HideAll()
    {
        activeToken = null;
        if (scrim != null && !scrim.IsDisposed)
        {
            if (scrim.Visible) scrim.Hide();
            scrim.Owner = null;
        }
    }

    private sealed class ScrimForm : Form
    {
        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x00000020 | 0x00000080; // WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW
                return cp;
            }
        }

        internal ScrimForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Enabled = false;
        }
    }
}

/// <summary>Custom-scrolled floating dropdown surface with themed slim scrollbar and high-contrast header.</summary>
internal abstract class PopupScrollPanel : Panel
{
    private int scrollOffset;
    private bool thumbHovered;
    private bool thumbDragging;
    private bool suppressedClick;
    private int dragAnchorY;
    private int dragStartScroll;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal int HoverIndex { get; set; } = -1;
    internal int ScrollOffset => scrollOffset;

    protected abstract int ItemCount { get; }
    protected abstract int RowHeight { get; }
    protected abstract int HeaderHeight { get; }
    protected abstract int Dpi { get; }
    protected abstract string HeaderTitle { get; }
    protected abstract int SelectedIndex { get; }

    protected virtual int PaddingTop => 6;
    protected virtual int PaddingBottom => 6;
    protected virtual int RowHorizontalInset => 8;

    protected abstract void OnItemActivated(int index);
    protected abstract void PaintRow(Graphics g, int index, Rectangle rowRect, bool selected, bool hovered);

    protected PopupScrollPanel()
    {
        DoubleBuffered = true;
        AutoScroll = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    private int ViewportTop => HeaderHeight + 2;
    private int ViewportHeight => Math.Max(1, Height - ViewportTop - 2);
    private int ContentHeight => PaddingTop + ItemCount * RowHeight + PaddingBottom;
    internal int MaxScroll => Math.Max(0, ContentHeight - ViewportHeight);
    internal bool HasScrollBar => MaxScroll > 0;
    private int ScrollGutter => HasScrollBar ? Theme.Scale(14, Dpi) : 0;

    internal void SyncLayout(int width, int height)
    {
        Size = new Size(width, height);
        scrollOffset = Math.Clamp(scrollOffset, 0, MaxScroll);
        BackColor = Theme.Current.PopupBg;
        Invalidate();
    }

    internal void SetScrollOffset(int value)
    {
        int clamped = Math.Clamp(value, 0, MaxScroll);
        if (clamped == scrollOffset) return;
        scrollOffset = clamped;
        Invalidate();
    }

    internal void EnsureVisible(int index)
    {
        if (index < 0 || index >= ItemCount || MaxScroll == 0)
        {
            scrollOffset = Math.Clamp(scrollOffset, 0, MaxScroll);
            return;
        }
        int itemTop = PaddingTop + index * RowHeight;
        int itemBottom = itemTop + RowHeight;
        if (itemTop < scrollOffset)
            SetScrollOffset(Math.Max(0, itemTop - 4));
        else if (itemBottom > scrollOffset + ViewportHeight)
            SetScrollOffset(itemBottom - ViewportHeight + 4);
    }

    internal void HandleWheel(int delta)
    {
        if (MaxScroll == 0 || delta == 0) return;
        int step = -(int)Math.Round((delta / 120.0) * Math.Max(RowHeight, Theme.Scale(40, Dpi)));
        if (step == 0) step = delta > 0 ? -12 : 12;
        SetScrollOffset(scrollOffset + step);
    }

    private Rectangle TrackRect
    {
        get
        {
            int trackW = Theme.Scale(10, Dpi);
            int rightMargin = Theme.Scale(4, Dpi);
            int padY = Theme.Scale(4, Dpi);
            return new Rectangle(
                Width - trackW - rightMargin,
                ViewportTop + padY,
                trackW,
                Math.Max(20, ViewportHeight - padY * 2));
        }
    }

    private Rectangle ThumbRect
    {
        get
        {
            var track = TrackRect;
            int thumbW = Math.Max(4, Theme.Scale(6, Dpi));
            int thumbH = Math.Min(track.Height, Math.Max(Theme.Scale(28, Dpi),
                (int)Math.Round(track.Height * (ViewportHeight / (double)Math.Max(1, ContentHeight)))));
            int travel = Math.Max(0, track.Height - thumbH);
            int thumbY = track.Top + (MaxScroll > 0 ? (int)Math.Round(travel * (scrollOffset / (double)MaxScroll)) : 0);
            int thumbX = track.Left + (track.Width - thumbW) / 2;
            return new Rectangle(thumbX, thumbY, thumbW, thumbH);
        }
    }

    private bool IsOverScrollbar(Point pt) =>
        HasScrollBar && pt.X >= TrackRect.Left - 3 && pt.Y >= ViewportTop;

    private int IndexAt(int y)
    {
        if (y < ViewportTop || y >= Height - 2) return -1;
        int topOffset = HeaderHeight + PaddingTop;
        int rel = y + scrollOffset - topOffset;
        if (rel < 0) return -1;
        int idx = rel / RowHeight;
        return idx >= 0 && idx < ItemCount ? idx : -1;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        suppressedClick = false;
        if (e.Button == MouseButtons.Left && IsOverScrollbar(e.Location))
        {
            thumbDragging = true;
            suppressedClick = true;
            Capture = true;
            var track = TrackRect;
            var thumb = ThumbRect;
            if (!thumb.Contains(e.Location))
            {
                int travel = Math.Max(1, track.Height - thumb.Height);
                double ratio = Math.Clamp((e.Y - track.Top - thumb.Height / 2.0) / travel, 0.0, 1.0);
                SetScrollOffset((int)Math.Round(ratio * MaxScroll));
            }
            dragAnchorY = e.Y;
            dragStartScroll = scrollOffset;
            Invalidate();
            base.OnMouseDown(e);
            return;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (thumbDragging)
        {
            var track = TrackRect;
            var thumb = ThumbRect;
            int travel = Math.Max(1, track.Height - thumb.Height);
            int deltaY = e.Y - dragAnchorY;
            SetScrollOffset(dragStartScroll + (int)Math.Round(deltaY / (double)travel * MaxScroll));
            base.OnMouseMove(e);
            return;
        }

        bool overBar = IsOverScrollbar(e.Location);
        int idx = overBar ? -1 : IndexAt(e.Y);
        if (overBar != thumbHovered || idx != HoverIndex)
        {
            thumbHovered = overBar;
            HoverIndex = idx;
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (thumbDragging)
        {
            thumbDragging = false;
            Capture = false;
            Invalidate();
            base.OnMouseUp(e);
            return;
        }

        bool suppress = suppressedClick;
        suppressedClick = false;
        if (e.Button == MouseButtons.Left && !suppress && !IsOverScrollbar(e.Location))
        {
            int idx = IndexAt(e.Y);
            if (idx >= 0) OnItemActivated(idx);
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        if (!thumbDragging && (HoverIndex != -1 || thumbHovered))
        {
            HoverIndex = -1;
            thumbHovered = false;
            Invalidate();
        }
        base.OnMouseLeave(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        HandleWheel(e.Delta);
        base.OnMouseWheel(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var p = Theme.Current;
        g.Clear(p.PopupBg);

        int hdrH = HeaderHeight;
        int rowH = RowHeight;
        int innerW = Math.Max(80, Width - RowHorizontalInset * 2 - ScrollGutter);

        var clipState = g.Save();
        g.SetClip(new Rectangle(2, hdrH, Math.Max(1, Width - 4), Math.Max(1, Height - hdrH - 2)));

        for (int i = 0; i < ItemCount; i++)
        {
            int y = hdrH + PaddingTop + i * rowH - scrollOffset;
            if (y + rowH < hdrH || y > Height) continue;
            var rowRect = new Rectangle(RowHorizontalInset, y, innerW, rowH);
            PaintRow(g, i, rowRect, i == SelectedIndex, i == HoverIndex);
        }

        if (HasScrollBar)
        {
            var track = TrackRect;
            using var trackPath = Theme.RoundedRect(track, track.Width / 2f);
            using var trackBrush = new SolidBrush(p.ScrollTrack);
            g.FillPath(trackBrush, trackPath);

            var thumb = ThumbRect;
            using var thumbPath = Theme.RoundedRect(thumb, thumb.Width / 2f);
            using var thumbBrush = new SolidBrush(thumbDragging || thumbHovered ? p.ScrollThumbHover : p.ScrollThumb);
            g.FillPath(thumbBrush, thumbPath);
        }

        g.Restore(clipState);

        // Elevated high-contrast header strip + subtle close cue + accented outer frame
        using (var hdrFill = new SolidBrush(p.PopupHeaderBg))
            g.FillRectangle(hdrFill, 2, 2, Width - 4, hdrH - 2);
        using (var hdrLine = new Pen(p.PopupItemBorder, 1f))
            g.DrawLine(hdrLine, 2, hdrH, Width - 3, hdrH);
        using (var hdrFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            TextRenderer.DrawText(g, HeaderTitle, hdrFont, new Rectangle(14, 2, Math.Max(40, Width - 64), hdrH - 2), p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        using (var escFont = new Font("Segoe UI", 7.75f))
            TextRenderer.DrawText(g, "Esc", escFont, new Rectangle(Width - 54, 2, 40, hdrH - 2), p.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        using var outerBorder = new Pen(p.PopupBorder, 2f);
        g.DrawRectangle(outerBorder, 1, 1, Width - 3, Height - 3);
    }
}

/// <summary>Forwards mouse-wheel events while hovering over an open floating dropdown list.</summary>
internal sealed class WheelForwardFilter(PopupScrollPanel target) : IMessageFilter
{
    private const int WmMouseWheel = 0x020A;

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg != WmMouseWheel || target.IsDisposed || !target.Visible) return false;
        if (!target.RectangleToScreen(target.ClientRectangle).Contains(Control.MousePosition)) return false;
        short delta = unchecked((short)((m.WParam.ToInt64() >> 16) & 0xFFFF));
        target.HandleWheel(delta);
        return true;
    }
}

/// <summary>Right-edge expand rail shown when the Activity log panel is minimized.</summary>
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

/// <summary>Modern dark/light/leaf themed dropdown control replacing legacy Win32 ComboBox.</summary>
internal sealed class ModernDropdown : Control
{
    private readonly List<SoundTrack> items = [];
    private readonly ToolStripDropDown dropDown;
    private readonly DropdownListPanel listPanel;
    private readonly WheelForwardFilter wheelFilter;
    private int selectedIndex = -1;
    private int dpi = 96;
    private bool hovered;
    private bool wheelFilterAttached;
    private long lastClosedTick;

    internal IReadOnlyList<SoundTrack> Items => items;
    internal int SelectedIndex => selectedIndex;
    internal SoundTrack? SelectedItem => selectedIndex >= 0 && selectedIndex < items.Count ? items[selectedIndex] : null;

    internal event EventHandler? SelectedIndexChanged;

    public ModernDropdown()
    {
        DoubleBuffered = true;
        TabStop = true;
        AccessibleRole = AccessibleRole.ComboBox;
        AccessibleName = "Warning sound";
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

        listPanel = new DropdownListPanel(this);
        wheelFilter = new WheelForwardFilter(listPanel);
        var host = new ToolStripControlHost(listPanel)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false
        };
        dropDown = new ToolStripDropDown
        {
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            AutoClose = true,
            DropShadowEnabled = true
        };
        dropDown.Items.Add(host);
        dropDown.Opened += (_, _) => Theme.ApplyRoundedCorners(dropDown.Handle);
        dropDown.Closed += (_, _) =>
        {
            DetachWheelFilter();
            PopupScrim.Hide(this);
            lastClosedTick = Environment.TickCount64;
            Invalidate();
        };
    }

    internal void SetScale(int targetDpi)
    {
        dpi = targetDpi;
        UpdateListSize();
        Invalidate();
    }

    internal void SetItems(IReadOnlyList<SoundTrack> newItems, int newSelectedIndex)
    {
        items.Clear();
        items.AddRange(newItems);
        selectedIndex = items.Count > 0 ? Math.Clamp(newSelectedIndex, 0, items.Count - 1) : -1;
        UpdateListSize();
        Invalidate();
    }

    internal void SelectIndex(int index)
    {
        if (index < 0 || index >= items.Count) return;
        bool changed = index != selectedIndex;
        selectedIndex = index;
        dropDown.Close();
        Invalidate();
        if (changed) SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    private int RowHeight => Theme.Scale(34, dpi);
    private int HeaderHeight => Theme.Scale(32, dpi);

    private void UpdateListSize()
    {
        int bodyHeight = Math.Max(RowHeight + 12, Math.Min(Theme.Scale(246, dpi), items.Count * RowHeight + 12));
        int totalHeight = HeaderHeight + bodyHeight + 4;
        int width = Math.Max(Theme.Scale(340, dpi), Width);
        listPanel.SyncLayout(width, totalHeight);
        if (dropDown.Items.Count > 0) dropDown.Items[0].Size = listPanel.Size;
    }

    private void AttachWheelFilter()
    {
        if (wheelFilterAttached) return;
        Application.AddMessageFilter(wheelFilter);
        wheelFilterAttached = true;
    }

    private void DetachWheelFilter()
    {
        if (!wheelFilterAttached) return;
        Application.RemoveMessageFilter(wheelFilter);
        wheelFilterAttached = false;
    }

    protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        Focus();
        if (e.Button == MouseButtons.Left && items.Count > 0 && Environment.TickCount64 - lastClosedTick > 180)
            ToggleDropDown();
        base.OnMouseClick(e);
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down or Keys.Enter or Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (items.Count == 0) { base.OnKeyDown(e); return; }
        switch (e.KeyCode)
        {
            case Keys.Down: SelectIndex(Math.Min(items.Count - 1, selectedIndex + 1)); e.Handled = true; break;
            case Keys.Up: SelectIndex(Math.Max(0, selectedIndex - 1)); e.Handled = true; break;
            case Keys.Space or Keys.Enter: ToggleDropDown(); e.Handled = true; break;
            default: base.OnKeyDown(e); break;
        }
    }

    private void ToggleDropDown()
    {
        if (dropDown.Visible) { dropDown.Close(); return; }
        dropDown.BackColor = Theme.Current.PopupBg;
        UpdateListSize();
        listPanel.EnsureVisible(selectedIndex);
        listPanel.HoverIndex = selectedIndex;
        AttachWheelFilter();
        PopupScrim.ShowOver(FindForm(), this);
        dropDown.Show(this, new Point(0, Height + 4));
        Theme.ApplyRoundedCorners(dropDown.Handle);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var p = Theme.Current;
        g.Clear(Parent?.BackColor ?? p.Card);

        var rect = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 2), Math.Max(1, Height - 2));
        using var path = Theme.RoundedRect(rect, 8f);
        using var fill = new SolidBrush(hovered || dropDown.Visible ? p.CardHover : p.Input);
        using var border = new Pen(dropDown.Visible || Focused ? p.Accent : p.InputBorder, dropDown.Visible ? 1.4f : 1f);
        g.FillPath(fill, path);
        g.DrawPath(border, path);

        // Small speaker icon on left
        int iconPad = Theme.Scale(12, dpi);
        float cy = Height / 2f;
        using (var spk = new Pen(p.Accent, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            g.DrawPolygon(spk, [
                new PointF(iconPad, cy - 2f),
                new PointF(iconPad + 3f, cy - 2f),
                new PointF(iconPad + 6.5f, cy - 5f),
                new PointF(iconPad + 6.5f, cy + 5f),
                new PointF(iconPad + 3f, cy + 2f),
                new PointF(iconPad, cy + 2f)
            ]);
            g.DrawArc(spk, iconPad + 6.5f, cy - 3.5f, 4f, 7f, -65f, 130f);
        }

        string text = SelectedItem?.Name ?? "No warning track";
        int textLeft = iconPad + Theme.Scale(18, dpi);
        int textRight = Width - Theme.Scale(28, dpi);
        TextRenderer.DrawText(g, text, Font, new Rectangle(textLeft, 0, Math.Max(20, textRight - textLeft), Height), p.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        float cx = Width - Theme.Scale(16, dpi);
        using var chev = new Pen(p.Accent, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        if (dropDown.Visible)
            g.DrawLines(chev, [new PointF(cx - 4f, cy + 2f), new PointF(cx, cy - 2.5f), new PointF(cx + 4f, cy + 2f)]);
        else
            g.DrawLines(chev, [new PointF(cx - 4f, cy - 2f), new PointF(cx, cy + 2.5f), new PointF(cx + 4f, cy - 2f)]);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DetachWheelFilter();
            PopupScrim.Hide(this);
            dropDown.Dispose();
            listPanel.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed class DropdownListPanel(ModernDropdown owner) : PopupScrollPanel
    {
        protected override int ItemCount => owner.items.Count;
        protected override int RowHeight => owner.RowHeight;
        protected override int HeaderHeight => owner.HeaderHeight;
        protected override int Dpi => owner.dpi;
        protected override string HeaderTitle => $"Select warning sound ({owner.items.Count})";
        protected override int SelectedIndex => owner.selectedIndex;

        protected override void OnItemActivated(int index) => owner.SelectIndex(index);

        protected override void PaintRow(Graphics g, int index, Rectangle rowRect, bool selected, bool hovered)
        {
            var p = Theme.Current;
            var itemRect = new Rectangle(rowRect.X, rowRect.Y + 2, rowRect.Width, Math.Max(16, rowRect.Height - 4));
            using var path = Theme.RoundedRect(itemRect, 7f);
            using (var fill = new SolidBrush(selected ? p.PopupItemSelected : hovered ? p.PopupItemHover : p.PopupItemBg))
                g.FillPath(fill, path);

            if (selected || hovered)
            {
                using var border = new Pen(selected ? p.Accent : p.PopupItemBorder, selected ? 1.3f : 1f);
                g.DrawPath(border, path);
            }

            var textRect = new Rectangle(itemRect.X + 12, itemRect.Y, Math.Max(40, itemRect.Width - 38), itemRect.Height);
            TextRenderer.DrawText(g, owner.items[index].Name, owner.Font, textRect, selected ? p.Accent : p.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (selected)
            {
                float cx = itemRect.Right - 14f;
                float cy = itemRect.Y + itemRect.Height / 2f;
                using var check = new Pen(p.Accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
                g.DrawLines(check, [new PointF(cx - 4f, cy), new PointF(cx - 1f, cy + 3.5f), new PointF(cx + 5f, cy - 3.5f)]);
            }
        }
    }
}

internal sealed class SourceItem(CaptureWindow window)
{
    internal CaptureWindow Window { get; } = window;
    internal Bitmap? Thumbnail { get; set; }
    internal string? CaptureMethod { get; set; }
    internal bool Unavailable { get; set; }
}

/// <summary>Visual capture source selector showing live frame thumbnails, title, and resolution.</summary>
internal sealed class SourcePicker : Control
{
    private readonly List<SourceItem> items = [];
    private readonly ToolStripDropDown dropDown;
    private readonly SourceListPanel listPanel;
    private readonly WheelForwardFilter wheelFilter;
    private CancellationTokenSource? thumbCts;
    private int generation;
    private int selectedIndex = -1;
    private int dpi = 96;
    private bool hovered;
    private bool wheelFilterAttached;
    private long lastClosedTick;

    internal CaptureWindow? SelectedWindow => selectedIndex >= 0 && selectedIndex < items.Count ? items[selectedIndex].Window : null;

    internal event EventHandler? SelectedSourceChanged;

    public SourcePicker()
    {
        DoubleBuffered = true;
        TabStop = true;
        Size = new Size(510, 94);
        AccessibleName = "Capture source";
        AccessibleRole = AccessibleRole.ComboBox;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

        listPanel = new SourceListPanel(this);
        wheelFilter = new WheelForwardFilter(listPanel);
        var host = new ToolStripControlHost(listPanel)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false
        };
        dropDown = new ToolStripDropDown
        {
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            AutoClose = true,
            DropShadowEnabled = true
        };
        dropDown.Items.Add(host);
        dropDown.Opened += (_, _) => Theme.ApplyRoundedCorners(dropDown.Handle);
        dropDown.Closed += (_, _) =>
        {
            DetachWheelFilter();
            PopupScrim.Hide(this);
            lastClosedTick = Environment.TickCount64;
            Invalidate();
        };
    }

    private int ThumbWidth => Theme.Scale(140, dpi);
    private int ThumbHeight => Theme.Scale(78, dpi);
    private int RowHeight => Theme.Scale(96, dpi);
    private int HeaderHeight => Theme.Scale(34, dpi);

    internal void SetScale(int targetDpi)
    {
        dpi = targetDpi;
        UpdateListPanelSize();
        Invalidate();
    }

    internal void SetSources(IReadOnlyList<CaptureWindow> windows)
    {
        var previous = SelectedWindow;
        CancelThumbnails();
        generation++;

        foreach (var item in items) item.Thumbnail?.Dispose();
        items.Clear();
        foreach (var w in windows) items.Add(new SourceItem(w));

        int match = previous == null ? -1 : items.FindIndex(item =>
            item.Window.Handle == previous.Handle && item.Window.DisplayDevice == previous.DisplayDevice);
        selectedIndex = items.Count > 0 ? (match >= 0 ? match : 0) : -1;

        UpdateListPanelSize();
        Invalidate();
        SelectedSourceChanged?.Invoke(this, EventArgs.Empty);
        _ = RefreshThumbnailsAsync(generation);
    }

    private void UpdateListPanelSize()
    {
        int rowsHeight = Math.Max(RowHeight + 12, Math.Min(Theme.Scale(336, dpi), items.Count * RowHeight + 12));
        int totalHeight = HeaderHeight + rowsHeight + 4;
        int width = Math.Max(Theme.Scale(460, dpi), Width + Theme.Scale(8, dpi));
        listPanel.SyncLayout(width, totalHeight);
        if (dropDown.Items.Count > 0) dropDown.Items[0].Size = listPanel.Size;
    }

    private void AttachWheelFilter()
    {
        if (wheelFilterAttached) return;
        Application.AddMessageFilter(wheelFilter);
        wheelFilterAttached = true;
    }

    private void DetachWheelFilter()
    {
        if (!wheelFilterAttached) return;
        Application.RemoveMessageFilter(wheelFilter);
        wheelFilterAttached = false;
    }

    private void CancelThumbnails()
    {
        try { thumbCts?.Cancel(); }
        catch (ObjectDisposedException) { }
        thumbCts?.Dispose();
        thumbCts = null;
    }

    private async Task RefreshThumbnailsAsync(int runGeneration)
    {
        var cts = new CancellationTokenSource();
        thumbCts = cts;
        var token = cts.Token;
        var snapshot = items.ToList();
        foreach (var item in snapshot)
        {
            if (token.IsCancellationRequested || IsDisposed || runGeneration != generation) return;
            try
            {
                var (thumb, method) = await Task.Run(() => CaptureThumb(item.Window), token);
                if (token.IsCancellationRequested || IsDisposed || runGeneration != generation)
                {
                    thumb.Dispose();
                    return;
                }
                item.Thumbnail?.Dispose();
                item.Thumbnail = thumb;
                item.CaptureMethod = method;
                item.Unavailable = false;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                if (IsDisposed || runGeneration != generation) return;
                item.Unavailable = true;
            }
            Invalidate();
            if (dropDown.Visible) listPanel.Invalidate();
        }
    }

    private static (Bitmap Thumb, string Method) CaptureThumb(CaptureWindow window)
    {
        var (full, method) = Desktop.CaptureWithMethod(window);
        using (full)
        {
            const int targetW = 280;
            const int targetH = 156;
            var thumb = new Bitmap(targetW, targetH, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                using var g = Graphics.FromImage(thumb);
                g.Clear(Color.FromArgb(9, 19, 17));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                double scale = Math.Min(targetW / (double)Math.Max(1, full.Width), targetH / (double)Math.Max(1, full.Height));
                int w = Math.Max(1, (int)Math.Round(full.Width * scale));
                int h = Math.Max(1, (int)Math.Round(full.Height * scale));
                int x = (targetW - w) / 2;
                int y = (targetH - h) / 2;
                g.DrawImage(full, new Rectangle(x, y, w, h));
                return (thumb, method);
            }
            catch
            {
                thumb.Dispose();
                throw;
            }
        }
    }

    internal void SelectIndex(int index)
    {
        if (index < 0 || index >= items.Count) return;
        bool changed = index != selectedIndex;
        selectedIndex = index;
        dropDown.Close();
        Invalidate();
        if (changed) SelectedSourceChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        Focus();
        if (e.Button == MouseButtons.Left && items.Count > 0 && Environment.TickCount64 - lastClosedTick > 180)
            ToggleDropDown();
        base.OnMouseClick(e);
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Up or Keys.Down or Keys.Enter or Keys.Space || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (items.Count == 0) { base.OnKeyDown(e); return; }
        switch (e.KeyCode)
        {
            case Keys.Down: SelectIndex(Math.Min(items.Count - 1, selectedIndex + 1)); e.Handled = true; break;
            case Keys.Up: SelectIndex(Math.Max(0, selectedIndex - 1)); e.Handled = true; break;
            case Keys.Space or Keys.Enter: ToggleDropDown(); e.Handled = true; break;
            default: base.OnKeyDown(e); break;
        }
    }

    private void ToggleDropDown()
    {
        if (dropDown.Visible) { dropDown.Close(); return; }
        dropDown.BackColor = Theme.Current.PopupBg;
        UpdateListPanelSize();
        listPanel.EnsureVisible(selectedIndex);
        listPanel.HoverIndex = selectedIndex;
        AttachWheelFilter();
        PopupScrim.ShowOver(FindForm(), this);
        dropDown.Show(this, new Point(-Theme.Scale(4, dpi), Height + 6));
        Theme.ApplyRoundedCorners(dropDown.Handle);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var p = Theme.Current;
        g.Clear(Parent?.BackColor ?? p.Card);

        var rect = new RectangleF(0.5f, 0.5f, Math.Max(1, Width - 2), Math.Max(1, Height - 2));
        using var path = Theme.RoundedRect(rect, 10f);
        using var fill = new SolidBrush(hovered || dropDown.Visible ? p.CardHover : p.Input);
        using var border = new Pen(dropDown.Visible || Focused ? p.Accent : p.InputBorder, dropDown.Visible ? 1.4f : 1f);
        g.FillPath(fill, path);
        g.DrawPath(border, path);

        if (selectedIndex < 0 || selectedIndex >= items.Count)
        {
            TextRenderer.DrawText(g, "No capture sources found. Click Refresh.", Font, ClientRectangle, p.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            return;
        }

        DrawItemContent(g, items[selectedIndex], ClientRectangle, isSelected: false, showChevron: true);
    }

    private void DrawItemContent(Graphics g, SourceItem item, Rectangle bounds, bool isSelected, bool showChevron)
    {
        var p = Theme.Current;
        int thumbW = ThumbWidth;
        int thumbH = ThumbHeight;
        int thumbX = bounds.X + Theme.Scale(10, dpi);
        int thumbY = bounds.Y + (bounds.Height - thumbH) / 2;
        var thumbRect = new Rectangle(thumbX, thumbY, thumbW, thumbH);
        using (var thumbPath = Theme.RoundedRect(thumbRect, 7f))
        {
            using var bg = new SolidBrush(p.Terminal);
            g.FillPath(bg, thumbPath);
            if (item.Thumbnail != null)
            {
                var state = g.Save();
                g.SetClip(thumbPath);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(item.Thumbnail, thumbRect);
                g.Restore(state);
            }
            else
            {
                string placeholder = item.Unavailable ? "No frame" : "Loading...";
                using var smallFont = new Font("Segoe UI", 8f);
                TextRenderer.DrawText(g, placeholder, smallFont, thumbRect, p.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            using var thumbBorder = new Pen(isSelected ? p.Accent : p.CardBorderStrong, isSelected ? 1.4f : 1f);
            g.DrawPath(thumbBorder, thumbPath);
        }

        int textLeft = thumbRect.Right + Theme.Scale(12, dpi);
        int rightReserve = showChevron ? Theme.Scale(32, dpi) : Theme.Scale(28, dpi);
        int textWidth = Math.Max(80, bounds.Right - textLeft - rightReserve);

        using var titleFont = new Font("Segoe UI", 9.75f, FontStyle.Bold);
        using var metaFont = new Font("Segoe UI", 8.5f);
        using var pillFont = new Font("Segoe UI", 7.75f, FontStyle.Bold);

        int titleH = Theme.Scale(24, dpi);
        int rowTopPad = bounds.Y + Math.Max(10, (bounds.Height - Theme.Scale(52, dpi)) / 2);
        var titleRect = new Rectangle(textLeft, rowTopPad, textWidth, titleH);
        TextRenderer.DrawText(g, item.Window.Title, titleFont, titleRect, p.TextPrimary,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        string kind = item.Window.KindLabel;
        var kindSize = TextRenderer.MeasureText(kind, pillFont);
        int pillW = kindSize.Width + Theme.Scale(12, dpi);
        int pillH = Theme.Scale(21, dpi);
        var pillRect = new Rectangle(textLeft, rowTopPad + Theme.Scale(28, dpi), pillW, pillH);
        using (var pillPath = Theme.RoundedRect(pillRect, 6f))
        {
            using var pillBg = new SolidBrush(p.AccentSoft);
            g.FillPath(pillBg, pillPath);
            TextRenderer.DrawText(g, kind, pillFont, pillRect, p.Accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        string details = item.Window.SizeLabel;
        if (!string.IsNullOrEmpty(item.CaptureMethod))
            details = string.IsNullOrEmpty(details) ? item.CaptureMethod : $"{details} · {item.CaptureMethod}";
        var metaRect = new Rectangle(pillRect.Right + Theme.Scale(8, dpi), pillRect.Y, Math.Max(40, textWidth - pillW - 8), pillH);
        TextRenderer.DrawText(g, details, metaFont, metaRect, p.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (showChevron)
        {
            float cx = bounds.Right - Theme.Scale(18, dpi);
            float cy = bounds.Y + bounds.Height / 2f;
            using var chev = new Pen(p.Accent, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            if (dropDown.Visible)
                g.DrawLines(chev, [new PointF(cx - 5f, cy + 2f), new PointF(cx, cy - 3f), new PointF(cx + 5f, cy + 2f)]);
            else
                g.DrawLines(chev, [new PointF(cx - 5f, cy - 2f), new PointF(cx, cy + 3f), new PointF(cx + 5f, cy - 2f)]);
        }
        else if (isSelected)
        {
            float cx = bounds.Right - Theme.Scale(16, dpi);
            float cy = bounds.Y + bounds.Height / 2f;
            using var checkPen = new Pen(p.Accent, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.DrawLines(checkPen, [new PointF(cx - 4.5f, cy), new PointF(cx - 1f, cy + 4f), new PointF(cx + 5.5f, cy - 4f)]);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DetachWheelFilter();
            PopupScrim.Hide(this);
            CancelThumbnails();
            foreach (var item in items) item.Thumbnail?.Dispose();
            items.Clear();
            dropDown.Dispose();
            listPanel.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed class SourceListPanel(SourcePicker owner) : PopupScrollPanel
    {
        protected override int ItemCount => owner.items.Count;
        protected override int RowHeight => owner.RowHeight;
        protected override int HeaderHeight => owner.HeaderHeight;
        protected override int Dpi => owner.dpi;
        protected override string HeaderTitle => $"Select capture source ({owner.items.Count})";
        protected override int SelectedIndex => owner.selectedIndex;

        protected override void OnItemActivated(int index) => owner.SelectIndex(index);

        protected override void PaintRow(Graphics g, int index, Rectangle rowRect, bool selected, bool hovered)
        {
            var p = Theme.Current;
            var itemRect = new Rectangle(rowRect.X, rowRect.Y + 3, rowRect.Width, Math.Max(40, rowRect.Height - 6));
            using var path = Theme.RoundedRect(itemRect, 9f);
            using var fill = new SolidBrush(selected ? p.PopupItemSelected : hovered ? p.PopupItemHover : p.PopupItemBg);
            using var border = new Pen(selected || hovered ? p.Accent : p.PopupItemBorder, selected ? 1.6f : 1f);
            g.FillPath(fill, path);
            g.DrawPath(border, path);
            owner.DrawItemContent(g, owner.items[index], itemRect, selected, showChevron: false);
        }
    }
}
