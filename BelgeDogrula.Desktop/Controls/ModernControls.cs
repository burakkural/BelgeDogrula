using System.Drawing.Drawing2D;

namespace BelgeDogrula.Desktop.Controls;

public enum VectorIconKind
{
    None,
    ShieldCheck,
    Upload,
    Code,
    Sun,
    Moon,
    Download,
    ExternalLink,
    Copy,
    Trash,
    Play,
    CheckCircle,
    XCircle,
    AlertTriangle,
    FileXml,
    Folder
}

public static class VectorIcons
{
    public static void Draw(Graphics g, VectorIconKind kind, RectangleF rect, Color color, float strokeWidth = 1.75f)
    {
        if (kind == VectorIconKind.None) return;

        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, strokeWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        float x = rect.X, y = rect.Y, w = rect.Width, h = rect.Height;
        float P(float n) => n / 24f;

        switch (kind)
        {
            case VectorIconKind.ShieldCheck:
                g.DrawPolygon(pen,
                [
                    new PointF(x + w * P(12), y + h * P(2)),
                    new PointF(x + w * P(20), y + h * P(5)),
                    new PointF(x + w * P(20), y + h * P(12)),
                    new PointF(x + w * P(12), y + h * P(21)),
                    new PointF(x + w * P(4), y + h * P(12)),
                    new PointF(x + w * P(4), y + h * P(5))
                ]);
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(9), y + h * P(12)),
                    new PointF(x + w * P(11), y + h * P(14)),
                    new PointF(x + w * P(15), y + h * P(9.5f))
                ]);
                break;

            case VectorIconKind.Upload:
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(4), y + h * P(15)),
                    new PointF(x + w * P(4), y + h * P(19)),
                    new PointF(x + w * P(20), y + h * P(19)),
                    new PointF(x + w * P(20), y + h * P(15))
                ]);
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(7), y + h * P(9)),
                    new PointF(x + w * P(12), y + h * P(4)),
                    new PointF(x + w * P(17), y + h * P(9))
                ]);
                g.DrawLine(pen, x + w * P(12), y + h * P(4), x + w * P(12), y + h * P(15));
                break;

            case VectorIconKind.Download:
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(4), y + h * P(15)),
                    new PointF(x + w * P(4), y + h * P(19)),
                    new PointF(x + w * P(20), y + h * P(19)),
                    new PointF(x + w * P(20), y + h * P(15))
                ]);
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(7), y + h * P(10)),
                    new PointF(x + w * P(12), y + h * P(15)),
                    new PointF(x + w * P(17), y + h * P(10))
                ]);
                g.DrawLine(pen, x + w * P(12), y + h * P(4), x + w * P(12), y + h * P(15));
                break;

            case VectorIconKind.Code:
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(8), y + h * P(7)),
                    new PointF(x + w * P(3), y + h * P(12)),
                    new PointF(x + w * P(8), y + h * P(17))
                ]);
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(16), y + h * P(7)),
                    new PointF(x + w * P(21), y + h * P(12)),
                    new PointF(x + w * P(16), y + h * P(17))
                ]);
                g.DrawLine(pen, x + w * P(14), y + h * P(5), x + w * P(10), y + h * P(19));
                break;

            case VectorIconKind.Sun:
                g.DrawEllipse(pen, x + w * P(8), y + h * P(8), w * P(8), h * P(8));
                for (int i = 0; i < 8; i++)
                {
                    double ang = i * Math.PI / 4.0;
                    float r1 = w * P(6.5f), r2 = w * P(9.5f);
                    float cx = x + w * 0.5f, cy = y + h * 0.5f;
                    g.DrawLine(pen,
                        cx + (float)Math.Cos(ang) * r1, cy + (float)Math.Sin(ang) * r1,
                        cx + (float)Math.Cos(ang) * r2, cy + (float)Math.Sin(ang) * r2);
                }
                break;

            case VectorIconKind.Moon:
                g.DrawArc(pen, x + w * P(4), y + h * P(4), w * P(16), h * P(16), 45, 250);
                g.DrawArc(pen, x + w * P(9), y + h * P(3), w * P(11), h * P(11), 95, 160);
                break;

            case VectorIconKind.ExternalLink:
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(18), y + h * P(13)),
                    new PointF(x + w * P(18), y + h * P(19)),
                    new PointF(x + w * P(5), y + h * P(19)),
                    new PointF(x + w * P(5), y + h * P(6)),
                    new PointF(x + w * P(11), y + h * P(6))
                ]);
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(15), y + h * P(4)),
                    new PointF(x + w * P(20), y + h * P(4)),
                    new PointF(x + w * P(20), y + h * P(9))
                ]);
                g.DrawLine(pen, x + w * P(11), y + h * P(13), x + w * P(20), y + h * P(4));
                break;

            case VectorIconKind.Copy:
                g.DrawRectangle(pen, x + w * P(9), y + h * P(9), w * P(11), h * P(11));
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(5), y + h * P(15)),
                    new PointF(x + w * P(4), y + h * P(15)),
                    new PointF(x + w * P(4), y + h * P(4)),
                    new PointF(x + w * P(15), y + h * P(4)),
                    new PointF(x + w * P(15), y + h * P(5))
                ]);
                break;

            case VectorIconKind.Trash:
                g.DrawLine(pen, x + w * P(4), y + h * P(6), x + w * P(20), y + h * P(6));
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(9), y + h * P(6)),
                    new PointF(x + w * P(9), y + h * P(3.5f)),
                    new PointF(x + w * P(15), y + h * P(3.5f)),
                    new PointF(x + w * P(15), y + h * P(6))
                ]);
                g.DrawRectangle(pen, x + w * P(6), y + h * P(6), w * P(12), h * P(14));
                break;

            case VectorIconKind.Play:
                g.DrawPolygon(pen,
                [
                    new PointF(x + w * P(7), y + h * P(5)),
                    new PointF(x + w * P(19), y + h * P(12)),
                    new PointF(x + w * P(7), y + h * P(19))
                ]);
                break;

            case VectorIconKind.CheckCircle:
                g.DrawEllipse(pen, x + w * P(3), y + h * P(3), w * P(18), h * P(18));
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(8.5f), y + h * P(12.5f)),
                    new PointF(x + w * P(11), y + h * P(15)),
                    new PointF(x + w * P(15.5f), y + h * P(9.5f))
                ]);
                break;

            case VectorIconKind.XCircle:
                g.DrawEllipse(pen, x + w * P(3), y + h * P(3), w * P(18), h * P(18));
                g.DrawLine(pen, x + w * P(9), y + h * P(9), x + w * P(15), y + h * P(15));
                g.DrawLine(pen, x + w * P(15), y + h * P(9), x + w * P(9), y + h * P(15));
                break;

            case VectorIconKind.AlertTriangle:
                g.DrawPolygon(pen,
                [
                    new PointF(x + w * P(12), y + h * P(3)),
                    new PointF(x + w * P(21), y + h * P(19)),
                    new PointF(x + w * P(3), y + h * P(19))
                ]);
                g.DrawLine(pen, x + w * P(12), y + h * P(9.5f), x + w * P(12), y + h * P(14));
                g.DrawLine(pen, x + w * P(12), y + h * P(16.5f), x + w * P(12), y + h * P(17));
                break;

            case VectorIconKind.FileXml:
                g.DrawPolygon(pen,
                [
                    new PointF(x + w * P(5), y + h * P(3)),
                    new PointF(x + w * P(15), y + h * P(3)),
                    new PointF(x + w * P(19), y + h * P(7)),
                    new PointF(x + w * P(19), y + h * P(21)),
                    new PointF(x + w * P(5), y + h * P(21))
                ]);
                g.DrawLines(pen,
                [
                    new PointF(x + w * P(14), y + h * P(3)),
                    new PointF(x + w * P(14), y + h * P(8)),
                    new PointF(x + w * P(19), y + h * P(8))
                ]);
                break;

            case VectorIconKind.Folder:
                g.DrawPolygon(pen,
                [
                    new PointF(x + w * P(3), y + h * P(5)),
                    new PointF(x + w * P(9.5f), y + h * P(5)),
                    new PointF(x + w * P(11.5f), y + h * P(7.5f)),
                    new PointF(x + w * P(21), y + h * P(7.5f)),
                    new PointF(x + w * P(21), y + h * P(19)),
                    new PointF(x + w * P(3), y + h * P(19))
                ]);
                break;
        }
    }

    public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }

        int d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        var arc = new Rectangle(bounds.Location, new Size(d, d));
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

public class RoundedCard : Panel
{
    public int CornerRadius { get; set; } = 10;
    public Color CardBackColor { get; set; } = Color.White;
    public Color BorderColor { get; set; } = Color.LightGray;
    public bool DashedBorder { get; set; }
    public Color? LeftAccentColor { get; set; }

    public RoundedCard()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var parentBg = Parent?.BackColor ?? BackColor;
        using var bgBrush = new SolidBrush(parentBg);
        e.Graphics.FillRectangle(bgBrush, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = VectorIcons.RoundedRect(rect, CornerRadius);
        using var fill = new SolidBrush(CardBackColor);
        e.Graphics.FillPath(fill, path);

        if (LeftAccentColor.HasValue)
        {
            var prevClip = e.Graphics.Clip;
            e.Graphics.SetClip(path);
            using var accentBrush = new SolidBrush(LeftAccentColor.Value);
            e.Graphics.FillRectangle(accentBrush, 0, 0, 4, Height);
            e.Graphics.Clip = prevClip;
        }

        using var pen = new Pen(BorderColor, DashedBorder ? 1.5f : 1f);
        if (DashedBorder) pen.DashStyle = DashStyle.Dash;
        e.Graphics.DrawPath(pen, path);
    }
}

public enum ButtonVariant
{
    Primary,
    Secondary,
    SidebarNav
}

public sealed class ModernButton : Button
{
    public ButtonVariant Variant { get; set; } = ButtonVariant.Secondary;
    public VectorIconKind Icon { get; set; } = VectorIconKind.None;
    public bool IsActiveNav { get; set; }
    public int CornerRadius { get; set; } = 6;
    private ThemePalette _palette = ThemeManager.GetPalette(false);
    private bool _hovered;
    private bool _pressed;

    public ModernButton()
    {
        DoubleBuffered = true;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs mevent) { _pressed = true; Invalidate(); base.OnMouseDown(mevent); }
    protected override void OnMouseUp(MouseEventArgs mevent) { _pressed = false; Invalidate(); base.OnMouseUp(mevent); }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var parentBg = Parent?.BackColor ?? _palette.Background;
        using (var clearBrush = new SolidBrush(parentBg))
        {
            g.FillRectangle(clearBrush, ClientRectangle);
        }

        Color bg, fg, border = Color.Transparent;
        if (!Enabled)
        {
            bg = _palette.SurfaceSubtle;
            fg = _palette.MutedForeground;
            border = _palette.BorderSubtle;
        }
        else if (Variant == ButtonVariant.Primary)
        {
            bg = _hovered || _pressed ? _palette.PrimaryHover : _palette.Primary;
            fg = _palette.OnPrimary;
        }
        else if (Variant == ButtonVariant.SidebarNav)
        {
            bg = IsActiveNav ? _palette.HoverSurface : (_hovered ? _palette.SurfaceSubtle : _palette.SidebarBg);
            fg = IsActiveNav ? _palette.PrimaryText : _palette.MutedForeground;
            border = IsActiveNav ? _palette.Border : Color.Transparent;
        }
        else
        {
            bg = _hovered || _pressed ? _palette.HoverSurface : _palette.SurfaceSubtle;
            fg = _palette.Foreground;
            border = _palette.Border;
        }

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using var path = VectorIcons.RoundedRect(rect, CornerRadius);
        using (var brush = new SolidBrush(bg))
        {
            g.FillPath(brush, path);
        }

        if (border != Color.Transparent)
        {
            using var pen = new Pen(border, 1f);
            g.DrawPath(pen, path);
        }

        if (Variant == ButtonVariant.SidebarNav && IsActiveNav)
        {
            using var barBrush = new SolidBrush(_palette.Primary);
            g.FillRectangle(barBrush, 2, 7, 3, Height - 14);
        }

        if (Focused && ShowFocusCues)
        {
            using var focusPen = new Pen(_palette.Primary, 1.5f);
            g.DrawPath(focusPen, path);
        }

        int padLeft = Variant == ButtonVariant.SidebarNav ? 14 : 10;
        var textFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                        (Variant == ButtonVariant.SidebarNav ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);

        if (Icon != VectorIconKind.None)
        {
            int iconSize = 16;
            if (Variant == ButtonVariant.SidebarNav)
            {
                VectorIcons.Draw(g, Icon, new RectangleF(padLeft, (Height - iconSize) / 2f, iconSize, iconSize), fg);
                var textRect = new Rectangle(padLeft + iconSize + 10, 0, Width - (padLeft + iconSize + 16), Height);
                TextRenderer.DrawText(g, Text, Font, textRect, fg, textFlags);
            }
            else
            {
                var measured = TextRenderer.MeasureText(Text, Font);
                int totalW = iconSize + 7 + measured.Width;
                int startX = Math.Max(8, (Width - totalW) / 2);
                VectorIcons.Draw(g, Icon, new RectangleF(startX, (Height - iconSize) / 2f, iconSize, iconSize), fg);
                var textRect = new Rectangle(startX + iconSize + 7, 0, measured.Width + 4, Height);
                TextRenderer.DrawText(g, Text, Font, textRect, fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            }
        }
        else
        {
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg, textFlags);
        }
    }
}

public sealed class OptionChip : CheckBox
{
    private ThemePalette _palette = ThemeManager.GetPalette(false);
    private bool _hovered;

    public OptionChip()
    {
        DoubleBuffered = true;
        AutoSize = false;
        Height = 36;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bgClear = new SolidBrush(Parent?.BackColor ?? _palette.Card))
        {
            g.FillRectangle(bgClear, ClientRectangle);
        }

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using var path = VectorIcons.RoundedRect(rect, 6);

        var bg = Checked ? _palette.HoverSurface : (_hovered ? _palette.SurfaceSubtle : _palette.Card);
        var border = Checked ? _palette.Primary : _palette.Border;

        using (var brush = new SolidBrush(bg)) g.FillPath(brush, path);
        using (var pen = new Pen(border, Checked ? 1.5f : 1f)) g.DrawPath(pen, path);

        // Checkbox indicator box
        var boxRect = new Rectangle(10, (Height - 16) / 2, 16, 16);
        using var boxPath = VectorIcons.RoundedRect(boxRect, 4);
        if (Checked)
        {
            using var fill = new SolidBrush(_palette.Primary);
            g.FillPath(fill, boxPath);
            using var checkPen = new Pen(_palette.OnPrimary, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(checkPen,
            [
                new PointF(boxRect.X + 3.5f, boxRect.Y + 8f),
                new PointF(boxRect.X + 6.8f, boxRect.Y + 11.5f),
                new PointF(boxRect.X + 12.5f, boxRect.Y + 4.8f)
            ]);
        }
        else
        {
            using var boxPen = new Pen(_palette.Border, 1.25f);
            g.DrawPath(boxPen, boxPath);
        }

        var textRect = new Rectangle(32, 0, Width - 38, Height);
        TextRenderer.DrawText(g, Text, Font, textRect, _palette.Foreground, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }
}

public sealed class TabBadgeInfo
{
    public string Title { get; set; } = string.Empty;
    public string? BadgeText { get; set; }
    public Color? BadgeBg { get; set; }
    public Color? BadgeFg { get; set; }
}

public sealed class ModernTabBar : Control
{
    private readonly List<TabBadgeInfo> _tabs = [];
    private readonly List<Rectangle> _tabRects = [];
    private int _selectedIndex;
    private int _hoverIndex = -1;
    private ThemePalette _palette = ThemeManager.GetPalette(false);

    public event EventHandler? SelectedIndexChanged;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (value < 0 || value >= _tabs.Count || _selectedIndex == value) return;
            _selectedIndex = value;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ModernTabBar()
    {
        DoubleBuffered = true;
        Height = 44;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
    }

    public void SetTabs(params string[] titles)
    {
        _tabs.Clear();
        foreach (var t in titles) _tabs.Add(new TabBadgeInfo { Title = t });
        Invalidate();
    }

    public void UpdateBadge(int index, string? text, Color? bg, Color? fg)
    {
        if (index < 0 || index >= _tabs.Count) return;
        _tabs[index].BadgeText = text;
        _tabs[index].BadgeBg = bg;
        _tabs[index].BadgeFg = fg;
        Invalidate();
    }

    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int nextHover = -1;
        for (int i = 0; i < _tabRects.Count; i++)
        {
            if (_tabRects[i].Contains(e.Location)) { nextHover = i; break; }
        }
        if (nextHover != _hoverIndex)
        {
            _hoverIndex = nextHover;
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hoverIndex = -1;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        for (int i = 0; i < _tabRects.Count; i++)
        {
            if (_tabRects[i].Contains(e.Location))
            {
                SelectedIndex = i;
                break;
            }
        }
        base.OnMouseClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (var bg = new SolidBrush(_palette.Card))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        using (var linePen = new Pen(_palette.BorderSubtle, 1f))
        {
            g.DrawLine(linePen, 0, Height - 1, Width, Height - 1);
        }

        _tabRects.Clear();
        int x = 12;
        using var boldFont = new Font(Font, FontStyle.Bold);
        using var badgeFont = new Font(Font.FontFamily, 7.5f, FontStyle.Bold);

        for (int i = 0; i < _tabs.Count; i++)
        {
            var tab = _tabs[i];
            bool active = i == _selectedIndex;
            bool hovered = i == _hoverIndex;
            var f = active ? boldFont : Font;

            var textSize = TextRenderer.MeasureText(tab.Title, f);
            int badgeW = 0;
            Size badgeTextSize = Size.Empty;
            if (!string.IsNullOrEmpty(tab.BadgeText))
            {
                badgeTextSize = TextRenderer.MeasureText(tab.BadgeText, badgeFont);
                badgeW = badgeTextSize.Width + 14;
            }

            int tabW = textSize.Width + 20 + (badgeW > 0 ? badgeW + 4 : 0);
            var rect = new Rectangle(x, 0, tabW, Height);
            _tabRects.Add(rect);

            if (hovered && !active)
            {
                using var hovBrush = new SolidBrush(_palette.SurfaceSubtle);
                g.FillRectangle(hovBrush, rect.X, 4, rect.Width, rect.Height - 6);
            }

            var fg = active ? _palette.PrimaryText : _palette.MutedForeground;
            var textRect = new Rectangle(rect.X + 10, 0, textSize.Width, Height - 2);
            TextRenderer.DrawText(g, tab.Title, f, textRect, fg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);

            if (badgeW > 0)
            {
                var badgeRect = new Rectangle(textRect.Right + 4, (Height - 20) / 2, badgeW, 20);
                using var badgePath = VectorIcons.RoundedRect(badgeRect, 10);
                using var badgeBrush = new SolidBrush(tab.BadgeBg ?? _palette.Muted);
                g.FillPath(badgeBrush, badgePath);
                TextRenderer.DrawText(g, tab.BadgeText, badgeFont, badgeRect, tab.BadgeFg ?? _palette.MutedForeground,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            }

            if (active)
            {
                using var barBrush = new SolidBrush(_palette.Primary);
                g.FillRectangle(barBrush, rect.X + 6, Height - 3, rect.Width - 12, 3);
            }

            x += tabW + 4;
        }
    }
}

public sealed class DropZoneCard : RoundedCard
{
    public VectorIconKind ZoneIcon { get; set; } = VectorIconKind.Upload;
    public string TitleText { get; set; } = string.Empty;
    public string SubtitleText { get; set; } = string.Empty;
    public bool IsDragOver { get; set; }
    public bool HasFile { get; set; }

    private ThemePalette _palette = ThemeManager.GetPalette(false);

    public DropZoneCard()
    {
        DashedBorder = true;
        AllowDrop = true;
        Cursor = Cursors.Hand;
    }

    public void ApplyPalette(ThemePalette palette)
    {
        _palette = palette;
        DashedBorder = !HasFile;
        CardBackColor = IsDragOver ? palette.HoverSurface : (HasFile ? palette.SurfaceSubtle : palette.Background);
        BorderColor = IsDragOver || HasFile ? palette.Primary : palette.Border;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int iconBoxSize = 44;
        var iconBox = new Rectangle((Width - iconBoxSize) / 2, 16, iconBoxSize, iconBoxSize);
        using (var path = VectorIcons.RoundedRect(iconBox, 10))
        using (var fill = new SolidBrush(HasFile ? _palette.HoverSurface : _palette.Muted))
        {
            g.FillPath(fill, path);
        }

        VectorIcons.Draw(g, ZoneIcon, new RectangleF(iconBox.X + 10, iconBox.Y + 10, 24, 24),
            HasFile ? _palette.PrimaryText : _palette.Primary);

        using var titleFont = new Font(Font.FontFamily, 10f, FontStyle.Bold);
        using var subFont = new Font(Font.FontFamily, 8.5f, FontStyle.Regular);

        var titleRect = new Rectangle(16, 68, Width - 32, 24);
        TextRenderer.DrawText(g, TitleText, titleFont, titleRect, _palette.Foreground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        var subRect = new Rectangle(16, 92, Width - 32, 22);
        TextRenderer.DrawText(g, SubtitleText, subFont, subRect, _palette.MutedForeground,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
}
