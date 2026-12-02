using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace MiddleClickBlocker.UI;

public sealed class RoundedCardPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 12;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color CardColor { get; set; } = Theme.CardSurface;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Theme.Border;

    public RoundedCardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Padding = new Padding(18, 14, 18, 14);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color surfaceBg = Parent is RoundedCardPanel card ? card.CardColor : Theme.Background;
        e.Graphics.Clear(surfaceBg);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using GraphicsPath path = Theme.CreateRoundedRectPath(rect, CornerRadius);
        using var fill = new SolidBrush(CardColor);
        using var border = new Pen(BorderColor, 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);
    }
}

public sealed class ModernToggleSwitch : Control
{
    private bool _checked;
    private bool _hovered;
    private float _thumbPosition; // 0f = off, 1f = on
    private readonly System.Windows.Forms.Timer _animTimer;

    public event EventHandler? CheckedChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color OnColor { get; set; } = Theme.Accent;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            _animTimer.Start();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ModernToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(46, 24);
        Cursor = Cursors.Hand;
        _animTimer = new System.Windows.Forms.Timer { Interval = 15 };
        _animTimer.Tick += (_, _) =>
        {
            float target = _checked ? 1f : 0f;
            float delta = target - _thumbPosition;
            if (Math.Abs(delta) < 0.08f)
            {
                _thumbPosition = target;
                _animTimer.Stop();
            }
            else
            {
                _thumbPosition += delta * 0.35f;
            }
            Invalidate();
        };
    }

    public void SetCheckedImmediate(bool value)
    {
        _checked = value;
        _thumbPosition = value ? 1f : 0f;
        _animTimer.Stop();
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            Checked = !Checked;
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color surfaceBg = Parent is RoundedCardPanel card ? card.CardColor : Theme.Background;
        e.Graphics.Clear(surfaceBg);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var trackRect = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
        using GraphicsPath trackPath = Theme.CreateRoundedRectPath(trackRect, (Height - 2f) / 2f);

        Color offColor = _hovered ? Color.FromArgb(58, 74, 65) : Color.FromArgb(44, 57, 50);
        Color activeColor = _hovered ? ControlPaint.Light(OnColor, 0.12f) : OnColor;
        Color trackColor = InterpolateColor(offColor, activeColor, _thumbPosition);

        using var trackBrush = new SolidBrush(trackColor);
        e.Graphics.FillPath(trackBrush, trackPath);

        float thumbSize = Height - 8f;
        float minX = 4f;
        float maxX = Width - thumbSize - 4f;
        float thumbX = minX + (maxX - minX) * _thumbPosition;
        using var thumbBrush = new SolidBrush(Color.White);
        e.Graphics.FillEllipse(thumbBrush, thumbX, 4f, thumbSize, thumbSize);
    }

    private static Color InterpolateColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _animTimer.Dispose();
        base.Dispose(disposing);
    }
}

public sealed class ModernButton : Button
{
    private bool _hovered;
    private bool _pressed;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsPrimary { get; set; }

    public ModernButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Font = Theme.BodyBoldFont;
        Size = new Size(110, 36);
    }

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs mevent) { _pressed = true; Invalidate(); base.OnMouseDown(mevent); }
    protected override void OnMouseUp(MouseEventArgs mevent) { _pressed = false; Invalidate(); base.OnMouseUp(mevent); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color surfaceBg = Parent is RoundedCardPanel card ? card.CardColor : Theme.Background;
        e.Graphics.Clear(surfaceBg);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using GraphicsPath path = Theme.CreateRoundedRectPath(rect, 8f);

        Color fill = IsPrimary
            ? (_pressed ? Theme.DarkGreen : _hovered ? Theme.AccentHover : Theme.PineGreen)
            : (_pressed ? Theme.CardSurface : _hovered ? Theme.CardElevated : Theme.CardSurface);

        using var brush = new SolidBrush(fill);
        e.Graphics.FillPath(brush, path);

        if (!IsPrimary)
        {
            using var pen = new Pen(_hovered ? Theme.SecondaryOrange : Theme.Border, 1f);
            e.Graphics.DrawPath(pen, path);
        }

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            ClientRectangle,
            IsPrimary ? Color.White : Theme.TextPrimary,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

public sealed class StatusPill : Control
{
    private bool _active;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsActive
    {
        get => _active;
        set { _active = value; Invalidate(); }
    }

    public StatusPill()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(140, 28);
        Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Color surfaceBg = Parent is RoundedCardPanel card ? card.CardColor : Theme.Background;
        e.Graphics.Clear(surfaceBg);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using GraphicsPath path = Theme.CreateRoundedRectPath(rect, (Height - 1.5f) / 2f);

        Color bg = _active ? Theme.ActiveGreenSoft : Theme.SecondaryOrangeSoft;
        Color dot = _active ? Theme.LimeBright : Theme.SecondaryOrange;
        Color fg = _active ? Color.FromArgb(217, 249, 157) : Color.FromArgb(253, 186, 116);
        string label = _active ? "BLOCKING ON" : "PAUSED";

        using var fill = new SolidBrush(bg);
        using var border = new Pen(_active ? Color.FromArgb(100, 34, 197, 94) : Color.FromArgb(90, 249, 115, 22), 1f);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);

        using var dotBrush = new SolidBrush(dot);
        e.Graphics.FillEllipse(dotBrush, 11f, (Height - 8f) / 2f, 8f, 8f);

        var textRect = new Rectangle(23, 0, Width - 27, Height);
        TextRenderer.DrawText(e.Graphics, label, Font, textRect, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

public sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkColorTable()) { }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? Theme.TextPrimary : Theme.TextMuted;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = e.ImageRectangle;
        using var brush = new SolidBrush(Theme.Accent);
        using var path = Theme.CreateRoundedRectPath(rect, 4f);
        e.Graphics.FillPath(brush, path);

        using var pen = new Pen(Color.White, 2f);
        e.Graphics.DrawLines(pen, new[]
        {
            new Point(rect.Left + 4, rect.Top + rect.Height / 2),
            new Point(rect.Left + rect.Width / 2 - 1, rect.Bottom - 4),
            new Point(rect.Right - 3, rect.Top + 4)
        });
    }

    private sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder => Theme.Border;
        public override Color MenuItemBorder => Theme.Border;
        public override Color MenuItemSelected => Theme.CardElevated;
        public override Color MenuStripGradientBegin => Theme.CardSurface;
        public override Color MenuStripGradientEnd => Theme.CardSurface;
        public override Color ToolStripDropDownBackground => Theme.CardSurface;
        public override Color ImageMarginGradientBegin => Theme.CardSurface;
        public override Color ImageMarginGradientMiddle => Theme.CardSurface;
        public override Color ImageMarginGradientEnd => Theme.CardSurface;
        public override Color SeparatorDark => Theme.Border;
        public override Color SeparatorLight => Theme.Border;
    }
}
