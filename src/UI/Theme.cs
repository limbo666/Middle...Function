using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace MiddleClickBlocker.UI;

public static class Theme
{
    // Dark pine-charcoal surfaces (no blue/purple tint)
    public static readonly Color Background = Color.FromArgb(15, 19, 17);
    public static readonly Color CardSurface = Color.FromArgb(23, 29, 26);
    public static readonly Color CardElevated = Color.FromArgb(31, 40, 35);
    public static readonly Color Border = Color.FromArgb(46, 61, 53);

    public static readonly Color TextPrimary = Color.FromArgb(244, 246, 245);
    public static readonly Color TextSecondary = Color.FromArgb(163, 177, 169);
    public static readonly Color TextMuted = Color.FromArgb(108, 124, 115);

    // Primary green palette: dark green, pine, emerald, lime
    public static readonly Color DarkGreen = Color.FromArgb(20, 83, 45);     // #14532D
    public static readonly Color PineGreen = Color.FromArgb(21, 128, 61);    // #15803D
    public static readonly Color Accent = Color.FromArgb(22, 163, 74);       // #16A34A
    public static readonly Color AccentHover = Color.FromArgb(34, 197, 94);  // #22C55E
    public static readonly Color LimeAccent = Color.FromArgb(132, 204, 22);  // #84CC16
    public static readonly Color LimeBright = Color.FromArgb(163, 230, 53);  // #A3E635
    public static readonly Color ActiveGreenSoft = Color.FromArgb(48, 22, 163, 74);

    // Secondary orange palette (for paused/secondary highlights)
    public static readonly Color SecondaryOrange = Color.FromArgb(249, 115, 22);      // #F97316
    public static readonly Color SecondaryOrangeLight = Color.FromArgb(251, 146, 60); // #FB923C
    public static readonly Color SecondaryOrangeSoft = Color.FromArgb(42, 234, 88, 12);

    public static readonly Color LinkColor = SecondaryOrangeLight;

    public static Font TitleFont => new("Segoe UI", 14.5f, FontStyle.Bold);
    public static Font SectionFont => new("Segoe UI", 9.5f, FontStyle.Bold);
    public static Font BodyFont => new("Segoe UI", 10f, FontStyle.Regular);
    public static Font BodyBoldFont => new("Segoe UI", 10f, FontStyle.Bold);
    public static Font CaptionFont => new("Segoe UI", 8.75f, FontStyle.Regular);

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void EnableDarkTitleBar(Form form)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)) return;
        int useImmersiveDarkMode = 1;
        _ = DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useImmersiveDarkMode, sizeof(int));
    }

    public static GraphicsPath CreateRoundedRectPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        float diameter = radius * 2f;
        if (diameter <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        var arc = new RectangleF(rect.Location, new SizeF(diameter, diameter));
        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}
