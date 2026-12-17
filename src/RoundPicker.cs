using System.Drawing.Drawing2D;

namespace Hannah;

internal sealed class RoundPicker : Control
{
    private int value;
    private int hover;

    [System.ComponentModel.DefaultValue(0)]
    internal int Value
    {
        get => value;
        set
        {
            int next = Math.Clamp(value, 0, 99);
            if (this.value == next) return;
            this.value = next;
            AccessibleDescription = Caption;
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
            Invalidate();
        }
    }

    private string Caption => Value == 0 ? "Continuous" : Value == 1 ? "1 round" : $"{Value} rounds";

    internal RoundPicker()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        TabStop = true;
        AccessibleName = "Attendance rounds";
        AccessibleRole = AccessibleRole.SpinButton;
        AccessibleDescription = Caption;
        Margin = Padding.Empty;
        Dock = DockStyle.Fill;
    }

    private int EndWidth => Math.Min(Width / 4, Height + Theme.Scale(3, DeviceDpi));
    private int Hit(int x) => x < EndWidth ? -1 : x >= Width - EndWidth ? 1 : 0;
    private bool Available(int direction) => Enabled && (direction < 0 ? Value > 0 : direction > 0 && Value < 99);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int next = Hit(e.X);
        Cursor = Available(next) ? Cursors.Hand : Cursors.Default;
        if (hover != next) { hover = next; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = 0;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (Enabled && e.Button == MouseButtons.Left) Value += Hit(e.X);
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled) return;
        switch (e.KeyCode)
        {
            case Keys.Left: case Keys.Down: case Keys.Subtract: Value--; break;
            case Keys.Right: case Keys.Up: case Keys.Add: Value++; break;
            case Keys.Home: Value = 0; break;
            case Keys.End: Value = 99; break;
            default: return;
        }
        e.Handled = true;
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = Theme.Current;
        g.Clear(p.Card);
        if (Width < 12 || Height < 12) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float scale = DeviceDpi / 96f;
        using var shell = Theme.RoundedRect(new RectangleF(1, 1, Width - 2, Height - 2), Height / 2f - 1);
        using var fill = new SolidBrush(Enabled ? p.Input : p.DisabledBg);
        using var border = new Pen(Focused ? p.Primary : p.CardBorderStrong, scale);
        g.FillPath(fill, shell);
        g.DrawPath(border, shell);
        foreach (int direction in new[] { -1, 1 })
        {
            bool active = Available(direction);
            float x = direction < 0 ? EndWidth / 2f : Width - EndWidth / 2f;
            float y = Height / 2f;
            float radius = y - 4 * scale;
            bool hot = active && hover == direction;
            using var disc = new SolidBrush(hot ? p.Primary : active ? p.SecondaryBg : p.Input);
            g.FillEllipse(disc, x - radius, y - radius, radius * 2, radius * 2);
            using var glyph = new Pen(hot ? p.PrimaryInk : active ? p.Primary : p.DisabledFg, 1.8f * scale)
                { StartCap = LineCap.Round, EndCap = LineCap.Round };
            float d = 4 * scale;
            g.DrawLine(glyph, x - d, y, x + d, y);
            if (direction > 0) g.DrawLine(glyph, x, y - d, x, y + d);
        }
        using var font = new Font("Segoe UI", 9, FontStyle.Bold);
        TextRenderer.DrawText(g, Caption, font, new Rectangle(EndWidth, 0, Width - 2 * EndWidth, Height),
            Enabled ? p.TextPrimary : p.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }
}
