using MiddleClickBlocker.Core;

namespace MiddleClickBlocker.UI;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly AppSettings _settings;
    private readonly MouseHookService _hookService;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _statusHeaderItem;
    private readonly ToolStripMenuItem _blockToggleItem;
    private readonly ToolStripMenuItem _startupToggleItem;
    private readonly Icon _enabledIcon;
    private readonly Icon _disabledIcon;

    private SettingsForm? _settingsForm;
    private AboutForm? _aboutForm;

    public TrayApplicationContext()
    {
        _settings = AppSettings.Load();
        _hookService = new MouseHookService();
        _hookService.UpdateRules(_settings.Rules);
        _enabledIcon = TrayIconFactory.CreateTrayIcon(true);
        _disabledIcon = TrayIconFactory.CreateTrayIcon(false);

        _statusHeaderItem = new ToolStripMenuItem("Middle... Function") { Enabled = false };

        _blockToggleItem = new ToolStripMenuItem("Block Middle Click")
        {
            CheckOnClick = false
        };
        _blockToggleItem.Click += (_, _) => SetBlocking(!_hookService.IsEnabled, showNotification: true);

        _startupToggleItem = new ToolStripMenuItem("Start with Windows")
        {
            CheckOnClick = false,
            Checked = StartupManager.IsEnabled()
        };
        _startupToggleItem.Click += (_, _) => SetStartup(!StartupManager.IsEnabled());

        var settingsItem = new ToolStripMenuItem("Settings...");
        settingsItem.Click += (_, _) => ShowSettings();

        var aboutItem = new ToolStripMenuItem("About...");
        aboutItem.Click += (_, _) => ShowAbout();

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitApplication();

        var contextMenu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            ShowImageMargin = true,
            Font = Theme.BodyFont
        };
        contextMenu.Items.AddRange(new ToolStripItem[]
        {
            _statusHeaderItem,
            new ToolStripSeparator(),
            _blockToggleItem,
            _startupToggleItem,
            new ToolStripSeparator(),
            settingsItem,
            aboutItem,
            new ToolStripSeparator(),
            exitItem
        });

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = contextMenu,
            Visible = true
        };
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                SetBlocking(!_hookService.IsEnabled, showNotification: true);
            }
        };
        _notifyIcon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ShowSettings();
            }
        };

        SetBlocking(_settings.BlockMiddleClick, showNotification: false);
    }

    private void SetBlocking(bool enable, bool showNotification)
    {
        try
        {
            _hookService.SetEnabled(enable);
            _settings.BlockMiddleClick = enable;
            _settings.Save();
            RefreshUiState();

            if (showNotification && _settings.ShowNotifications)
            {
                _notifyIcon.ShowBalloonTip(
                    1500,
                    "Middle... Function",
                    enable ? "Middle mouse click interception is ON." : "Middle mouse click interception is OFF.",
                    ToolTipIcon.Info);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Middle... Function", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SetStartup(bool enable)
    {
        try
        {
            StartupManager.SetEnabled(enable);
            RefreshUiState();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not update Windows Startup setting:\n{ex.Message}",
                "Middle... Function", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RefreshUiState()
    {
        bool blocking = _hookService.IsEnabled;
        bool startup = StartupManager.IsEnabled();

        _blockToggleItem.Checked = blocking;
        _startupToggleItem.Checked = startup;
        _statusHeaderItem.Text = blocking ? "Status: Blocking ON" : "Status: Blocking OFF";
        _notifyIcon.Icon = blocking ? _enabledIcon : _disabledIcon;
        _notifyIcon.Text = blocking ? "Middle... Function (ON)" : "Middle... Function (OFF)";

        _settingsForm?.SyncState(blocking, startup);
    }

    private void ShowSettings()
    {
        _settingsForm ??= new SettingsForm(
            _hookService,
            _settings,
            enable => SetBlocking(enable, showNotification: false),
            SetStartup,
            () => _hookService.UpdateRules(_settings.Rules),
            ShowAbout);

        _settingsForm.SyncState(_hookService.IsEnabled, StartupManager.IsEnabled());
        if (!_settingsForm.Visible)
        {
            _settingsForm.Show();
        }
        _settingsForm.Activate();
    }

    private void ShowAbout()
    {
        _aboutForm ??= new AboutForm();
        if (!_aboutForm.Visible)
        {
            _aboutForm.Show();
        }
        _aboutForm.Activate();
    }

    private void ExitApplication()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _hookService.Dispose();
        _enabledIcon.Dispose();
        _disabledIcon.Dispose();
        _settingsForm?.Dispose();
        _aboutForm?.Dispose();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _notifyIcon.Dispose();
            _hookService.Dispose();
            _enabledIcon.Dispose();
            _disabledIcon.Dispose();
            _settingsForm?.Dispose();
            _aboutForm?.Dispose();
        }
        base.Dispose(disposing);
    }
}
