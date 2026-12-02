using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

namespace MiddleClickBlocker.UI;

public static class TrayIconFactory
{
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);

    public static Icon LoadAppIcon()
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        string? resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("no_middle.ico", StringComparison.OrdinalIgnoreCase));

        if (resourceName is not null)
        {
            using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is not null)
            {
                return new Icon(stream, new Size(32, 32));
            }
        }

        string? exePath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(exePath) && File.Exists(exePath))
        {
            Icon? extracted = Icon.ExtractAssociatedIcon(exePath);
            if (extracted is not null) return extracted;
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    public static Icon CreateTrayIcon(bool blockingEnabled)
    {
        using Icon baseIcon = LoadAppIcon();
        if (blockingEnabled)
        {
            return (Icon)baseIcon.Clone();
        }

        // Render a dimmed grayscale version of no_middle.ico when blocking is paused (OFF)
        using Bitmap src = baseIcon.ToBitmap();
        using var dimmed = new Bitmap(32, 32);
        using Graphics g = Graphics.FromImage(dimmed);

        var colorMatrix = new ColorMatrix(new[]
        {
            new[] { 0.30f, 0.30f, 0.30f, 0f, 0f },
            new[] { 0.59f, 0.59f, 0.59f, 0f, 0f },
            new[] { 0.11f, 0.11f, 0.11f, 0f, 0f },
            new[] { 0f,    0f,    0f,    0.55f, 0f },
            new[] { 0f,    0f,    0f,    0f, 1f }
        });

        using var attrs = new ImageAttributes();
        attrs.SetColorMatrix(colorMatrix);
        g.DrawImage(src, new Rectangle(0, 0, 32, 32), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, attrs);

        IntPtr hIcon = dimmed.GetHicon();
        try
        {
            using Icon temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    public static Image? LoadEmbeddedLogo()
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        string? resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("no_middle.png", StringComparison.OrdinalIgnoreCase));

        if (resourceName is null) return null;

        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null) return null;

        using var temp = Image.FromStream(stream);
        return new Bitmap(temp);
    }

    public static string GetAppVersionString()
    {
        Version? v = Assembly.GetExecutingAssembly().GetName().Version;
        return v is not null ? $"{v.Major}.{v.Minor}.{v.Build}" : "1.0.0";
    }
}
