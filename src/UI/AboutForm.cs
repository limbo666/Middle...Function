using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace MiddleClickBlocker.UI;

public sealed class AboutForm : Form
{
    private readonly Image? _logoImage;

    public AboutForm()
    {
        Text = "About Middle... Function";
        ClientSize = new Size(460, 505);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.TextPrimary;
        Font = Theme.BodyFont;
        Icon = TrayIconFactory.LoadAppIcon();

        _logoImage = TrayIconFactory.LoadEmbeddedLogo();

        // Rounded logo showcase
        var logoBox = new PictureBox
        {
            Size = new Size(104, 104),
            Location = new Point((ClientSize.Width - 104) / 2, 24),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Image = _logoImage
        };
        logoBox.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = Theme.CreateRoundedRectPath(new RectangleF(0.5f, 0.5f, logoBox.Width - 1.5f, logoBox.Height - 1.5f), 20f);
            using var border = new Pen(Theme.Border, 1.5f);
            e.Graphics.DrawPath(border, path);
        };

        var appTitle = new Label
        {
            Text = "Middle... Function",
            Font = Theme.TitleFont,
            ForeColor = Theme.TextPrimary,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(ClientSize.Width, 30),
            Location = new Point(0, 140)
        };

        var versionLabel = new Label
        {
            Text = $"Version {TrayIconFactory.GetAppVersionString()}",
            Font = Theme.CaptionFont,
            ForeColor = Theme.LimeBright,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(ClientSize.Width, 20),
            Location = new Point(0, 170)
        };

        var descriptionLabel = new Label
        {
            Text = "A lightweight Windows tray utility that globally disables middle mouse clicks while keeping scrolling intact, with sanitized per-application key and Windows action remapping.",
            Font = Theme.BodyFont,
            ForeColor = Theme.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(396, 68),
            Location = new Point(32, 196)
        };

        var infoCard = new RoundedCardPanel
        {
            Location = new Point(30, 282),
            Size = new Size(400, 134)
        };

        AddCredentialRow(infoCard, 14, "Author", "Created by Nikos Georgousis");
        AddCredentialRow(infoCard, 42, "Date", "Dec 2026");

        var orgKeyLabel = new Label
        {
            Text = "Studio",
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(18, 72)
        };

        var orgLink = new LinkLabel
        {
            Text = "Hand Water Pump",
            Font = Theme.BodyBoldFont,
            LinkColor = Theme.LinkColor,
            ActiveLinkColor = Color.White,
            VisitedLinkColor = Theme.LinkColor,
            LinkBehavior = LinkBehavior.HoverUnderline,
            AutoSize = true,
            Location = new Point(108, 70),
            Cursor = Cursors.Hand
        };
        orgLink.LinkClicked += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://georgousis.info") { UseShellExecute = true });
            }
            catch
            {
                // Ignore if no default browser is configured.
            }
        };

        infoCard.Controls.AddRange(new Control[] { orgKeyLabel, orgLink });
        AddCredentialRow(infoCard, 98, "License", "Apache License 2.0");

        var closeButton = new ModernButton
        {
            Text = "Close",
            IsPrimary = true,
            Location = new Point((ClientSize.Width - 110) / 2, 438),
            Size = new Size(110, 36)
        };
        closeButton.Click += (_, _) => Hide();

        Controls.AddRange(new Control[]
        {
            logoBox, appTitle, versionLabel, descriptionLabel, infoCard, closeButton
        });
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.EnableDarkTitleBar(this);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _logoImage?.Dispose();
        base.OnFormClosing(e);
    }

    private static void AddCredentialRow(Panel parent, int top, string key, string value)
    {
        var keyLbl = new Label
        {
            Text = key,
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(18, top + 2)
        };

        var valLbl = new Label
        {
            Text = value,
            Font = Theme.BodyFont,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(108, top)
        };

        parent.Controls.AddRange(new Control[] { keyLbl, valLbl });
    }
}
