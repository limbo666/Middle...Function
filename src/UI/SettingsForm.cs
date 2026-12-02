using MiddleClickBlocker.Core;

namespace MiddleClickBlocker.UI;

public sealed class SettingsForm : Form
{
    private readonly MouseHookService _hookService;
    private readonly AppSettings _settings;
    private readonly Action<bool> _onToggleBlocking;
    private readonly Action<bool> _onToggleStartup;
    private readonly Action _onRulesChanged;
    private readonly Action _onOpenAbout;

    private readonly StatusPill _statusPill;
    private readonly Label _blockedCounterLabel;

    // Tab buttons & pages
    private readonly ModernButton _tabGeneralBtn;
    private readonly ModernButton _tabRulesBtn;
    private readonly ModernButton _tabDiagBtn;
    private readonly Panel _generalPage;
    private readonly Panel _rulesPage;
    private readonly Panel _diagPage;

    // General controls
    private readonly ModernToggleSwitch _blockToggle;
    private readonly ModernToggleSwitch _notifyToggle;
    private readonly ModernToggleSwitch _startupToggle;
    private readonly RoundedCardPanel _testPad;
    private readonly Label _testPadLabel;

    // Rules controls
    private readonly ListView _rulesListView;

    // Diagnostics controls
    private readonly Label _diagFgProcLabel;
    private readonly Label _diagFgTitleLabel;
    private readonly Label _diagCursorLabel;
    private readonly Label _diagRuleMatchLabel;
    private readonly ListBox _diagLogBox;
    private readonly System.Windows.Forms.Timer _diagTimer;

    private bool _suppressEvents;

    public SettingsForm(
        MouseHookService hookService,
        AppSettings settings,
        Action<bool> onToggleBlocking,
        Action<bool> onToggleStartup,
        Action onRulesChanged,
        Action onOpenAbout)
    {
        _hookService = hookService;
        _settings = settings;
        _onToggleBlocking = onToggleBlocking;
        _onToggleStartup = onToggleStartup;
        _onRulesChanged = onRulesChanged;
        _onOpenAbout = onOpenAbout;

        Text = "Middle... Function — Settings";
        ClientSize = new Size(580, 596);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        ForeColor = Theme.TextPrimary;
        Font = Theme.BodyFont;
        Icon = TrayIconFactory.LoadAppIcon();

        // Header
        var titleLabel = new Label
        {
            Text = "Middle... Function",
            Font = Theme.TitleFont,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(24, 18)
        };

        var subtitleLabel = new Label
        {
            Text = "Global middle-click control & per-window actions",
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(26, 46)
        };

        _statusPill = new StatusPill
        {
            Location = new Point(416, 20),
            IsActive = _hookService.IsEnabled
        };

        _blockedCounterLabel = new Label
        {
            Text = FormatCounters(),
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextSecondary,
            TextAlign = ContentAlignment.MiddleRight,
            Size = new Size(200, 18),
            Location = new Point(356, 50)
        };

        // Tab bar
        _tabGeneralBtn = new ModernButton { Text = "General", Location = new Point(24, 80), Size = new Size(110, 32) };
        _tabRulesBtn = new ModernButton { Text = "App Rules", Location = new Point(142, 80), Size = new Size(120, 32) };
        _tabDiagBtn = new ModernButton { Text = "Diagnostics", Location = new Point(270, 80), Size = new Size(120, 32) };

        _tabGeneralBtn.Click += (_, _) => SwitchTab(0);
        _tabRulesBtn.Click += (_, _) => SwitchTab(1);
        _tabDiagBtn.Click += (_, _) => SwitchTab(2);

        var tabDivider = new Panel
        {
            BackColor = Theme.Border,
            Location = new Point(24, 120),
            Size = new Size(532, 1)
        };

        // Page container
        var pageHost = new Panel
        {
            Location = new Point(24, 130),
            Size = new Size(532, 400),
            BackColor = Theme.Background
        };

        // === PAGE 1: GENERAL ===
        _generalPage = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };

        var interceptionTitle = new Label
        {
            Text = "INTERCEPTION",
            Font = Theme.SectionFont,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(2, 4)
        };

        var interceptionCard = new RoundedCardPanel
        {
            Location = new Point(0, 26),
            Size = new Size(532, 132)
        };

        _blockToggle = new ModernToggleSwitch { OnColor = Theme.Accent };
        _blockToggle.SetCheckedImmediate(_hookService.IsEnabled);
        _blockToggle.CheckedChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _onToggleBlocking(_blockToggle.Checked);
        };

        _notifyToggle = new ModernToggleSwitch { OnColor = Theme.PineGreen };
        _notifyToggle.SetCheckedImmediate(_settings.ShowNotifications);
        _notifyToggle.CheckedChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _settings.ShowNotifications = _notifyToggle.Checked;
            _settings.Save();
        };

        AddSettingRow(interceptionCard, 16, "Block Middle Click", "Swallow middle button clicks when no app rule applies", _blockToggle);
        AddDivider(interceptionCard, 66);
        AddSettingRow(interceptionCard, 78, "Tray Notifications", "Show balloon tip when toggling from the tray", _notifyToggle);

        var systemTitle = new Label
        {
            Text = "SYSTEM",
            Font = Theme.SectionFont,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(2, 174)
        };

        var systemCard = new RoundedCardPanel
        {
            Location = new Point(0, 196),
            Size = new Size(532, 68)
        };

        _startupToggle = new ModernToggleSwitch { OnColor = Theme.PineGreen };
        _startupToggle.SetCheckedImmediate(StartupManager.IsEnabled());
        _startupToggle.CheckedChanged += (_, _) =>
        {
            if (_suppressEvents) return;
            _onToggleStartup(_startupToggle.Checked);
        };

        AddSettingRow(systemCard, 16, "Start with Windows", "Launch automatically on sign-in (Registry Run)", _startupToggle);

        _testPad = new RoundedCardPanel
        {
            Location = new Point(0, 284),
            Size = new Size(532, 86),
            CardColor = Theme.CardElevated,
            Cursor = Cursors.Hand
        };

        _testPadLabel = new Label
        {
            Text = "Middle-click anywhere in this box to test global interception",
            Font = Theme.BodyFont,
            ForeColor = Theme.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill,
            Cursor = Cursors.Hand
        };
        _testPadLabel.MouseDown += OnTestPadMouseDown;
        _testPad.MouseDown += OnTestPadMouseDown;
        _testPad.Controls.Add(_testPadLabel);

        _generalPage.Controls.AddRange(new Control[]
        {
            interceptionTitle, interceptionCard, systemTitle, systemCard, _testPad
        });

        // === PAGE 2: APP RULES ===
        _rulesPage = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Visible = false };

        var addRuleBtn = new ModernButton { Text = "+ Add Rule", IsPrimary = true, Location = new Point(0, 4), Size = new Size(110, 32), Font = Theme.CaptionFont };
        var editRuleBtn = new ModernButton { Text = "Edit", Location = new Point(118, 4), Size = new Size(80, 32), Font = Theme.CaptionFont };
        var toggleRuleBtn = new ModernButton { Text = "Toggle ON/OFF", Location = new Point(206, 4), Size = new Size(118, 32), Font = Theme.CaptionFont };
        var deleteRuleBtn = new ModernButton { Text = "Delete", Location = new Point(332, 4), Size = new Size(82, 32), Font = Theme.CaptionFont };

        addRuleBtn.Click += (_, _) => AddRule();
        editRuleBtn.Click += (_, _) => EditSelectedRule();
        toggleRuleBtn.Click += (_, _) => ToggleSelectedRule();
        deleteRuleBtn.Click += (_, _) => DeleteSelectedRule();

        _rulesListView = new ListView
        {
            Location = new Point(0, 46),
            Size = new Size(532, 310),
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            GridLines = false,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            BackColor = Theme.CardSurface,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.CaptionFont
        };
        _rulesListView.Columns.Add("State", 54);
        _rulesListView.Columns.Add("Program", 118);
        _rulesListView.Columns.Add("Title Filter", 110);
        _rulesListView.Columns.Add("Action", 244);
        _rulesListView.DoubleClick += (_, _) => EditSelectedRule();

        var rulesHint = new Label
        {
            Text = "Always sanitized: rules only fire when the target app is both focused and under the mouse cursor.",
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(0, 366)
        };

        _rulesPage.Controls.AddRange(new Control[]
        {
            addRuleBtn, editRuleBtn, toggleRuleBtn, deleteRuleBtn, _rulesListView, rulesHint
        });

        // === PAGE 3: DIAGNOSTICS ===
        _diagPage = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Visible = false };

        var liveCard = new RoundedCardPanel
        {
            Location = new Point(0, 4),
            Size = new Size(532, 118)
        };

        _diagFgProcLabel = new Label { Location = new Point(16, 12), Size = new Size(500, 20), Font = Theme.CaptionFont, ForeColor = Theme.TextPrimary };
        _diagFgTitleLabel = new Label { Location = new Point(16, 36), Size = new Size(500, 20), Font = Theme.CaptionFont, ForeColor = Theme.TextSecondary };
        _diagCursorLabel = new Label { Location = new Point(16, 60), Size = new Size(500, 20), Font = Theme.CaptionFont, ForeColor = Theme.TextSecondary };
        _diagRuleMatchLabel = new Label { Location = new Point(16, 84), Size = new Size(500, 20), Font = Theme.CaptionFont, ForeColor = Theme.LimeBright };
        liveCard.Controls.AddRange(new Control[] { _diagFgProcLabel, _diagFgTitleLabel, _diagCursorLabel, _diagRuleMatchLabel });

        var logTitle = new Label
        {
            Text = "RECENT MIDDLE-CLICK EVENTS",
            Font = Theme.SectionFont,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(2, 134)
        };

        var clearLogBtn = new ModernButton
        {
            Text = "Clear Log",
            Location = new Point(442, 128),
            Size = new Size(90, 26),
            Font = Theme.CaptionFont
        };

        _diagLogBox = new ListBox
        {
            Location = new Point(0, 160),
            Size = new Size(532, 224),
            BackColor = Theme.CardSurface,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 8.5f),
            HorizontalScrollbar = true
        };
        clearLogBtn.Click += (_, _) => _diagLogBox.Items.Clear();

        _diagPage.Controls.AddRange(new Control[] { liveCard, logTitle, clearLogBtn, _diagLogBox });

        pageHost.Controls.AddRange(new Control[] { _generalPage, _rulesPage, _diagPage });

        // Footer
        var aboutButton = new ModernButton
        {
            Text = "About",
            Location = new Point(24, 544),
            Size = new Size(100, 36)
        };
        aboutButton.Click += (_, _) => _onOpenAbout();

        var hideButton = new ModernButton
        {
            Text = "Hide to Tray",
            IsPrimary = true,
            Location = new Point(436, 544),
            Size = new Size(120, 36)
        };
        hideButton.Click += (_, _) => Hide();

        Controls.AddRange(new Control[]
        {
            titleLabel, subtitleLabel, _statusPill, _blockedCounterLabel,
            _tabGeneralBtn, _tabRulesBtn, _tabDiagBtn, tabDivider,
            pageHost, aboutButton, hideButton
        });

        _diagTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _diagTimer.Tick += (_, _) => RefreshLiveInspector();

        _hookService.ClickBlocked += OnHookClickBlocked;
        _hookService.DiagnosticLogged += OnDiagnosticLogged;

        RefreshRulesList();
        SwitchTab(0);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.EnableDarkTitleBar(this);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        _diagTimer.Enabled = Visible && _diagPage.Visible;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            _diagTimer.Stop();
            Hide();
            return;
        }

        _diagTimer.Dispose();
        _hookService.ClickBlocked -= OnHookClickBlocked;
        _hookService.DiagnosticLogged -= OnDiagnosticLogged;
        base.OnFormClosing(e);
    }

    public void SyncState(bool blockingEnabled, bool startupEnabled)
    {
        _suppressEvents = true;
        _blockToggle.SetCheckedImmediate(blockingEnabled);
        _startupToggle.SetCheckedImmediate(startupEnabled);
        _statusPill.IsActive = blockingEnabled;
        _suppressEvents = false;
    }

    private void SwitchTab(int index)
    {
        _generalPage.Visible = index == 0;
        _rulesPage.Visible = index == 1;
        _diagPage.Visible = index == 2;

        _tabGeneralBtn.IsPrimary = index == 0;
        _tabRulesBtn.IsPrimary = index == 1;
        _tabDiagBtn.IsPrimary = index == 2;
        _tabGeneralBtn.Invalidate();
        _tabRulesBtn.Invalidate();
        _tabDiagBtn.Invalidate();

        _diagTimer.Enabled = Visible && index == 2;
        if (_diagTimer.Enabled) RefreshLiveInspector();
    }

    private void RefreshRulesList()
    {
        _rulesListView.BeginUpdate();
        _rulesListView.Items.Clear();

        foreach (AppRule rule in _settings.Rules)
        {
            var item = new ListViewItem(rule.Enabled ? "ON" : "OFF")
            {
                Tag = rule,
                ForeColor = rule.Enabled ? Theme.LimeBright : Theme.TextMuted
            };
            item.SubItems.Add(rule.IsAnyWindow ? "* (Any Window)" : rule.ProcessName);
            item.SubItems.Add(string.IsNullOrWhiteSpace(rule.TitleContains) ? "*" : rule.TitleContains);
            item.SubItems.Add(rule.GetActionSummary());
            _rulesListView.Items.Add(item);
        }

        _rulesListView.EndUpdate();
    }

    private AppRule? GetSelectedRule() =>
        _rulesListView.SelectedItems.Count > 0 ? _rulesListView.SelectedItems[0].Tag as AppRule : null;

    private void AddRule()
    {
        using var dlg = new RuleEditorDialog();
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _settings.Rules.Add(dlg.Rule);
            CommitRulesChange();
        }
    }

    private void EditSelectedRule()
    {
        AppRule? selected = GetSelectedRule();
        if (selected is null) return;

        using var dlg = new RuleEditorDialog(selected);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            int idx = _settings.Rules.IndexOf(selected);
            if (idx >= 0) _settings.Rules[idx] = dlg.Rule;
            CommitRulesChange();
        }
    }

    private void ToggleSelectedRule()
    {
        AppRule? selected = GetSelectedRule();
        if (selected is null) return;
        selected.Enabled = !selected.Enabled;
        CommitRulesChange();
    }

    private void DeleteSelectedRule()
    {
        AppRule? selected = GetSelectedRule();
        if (selected is null) return;
        _settings.Rules.Remove(selected);
        CommitRulesChange();
    }

    private void CommitRulesChange()
    {
        _settings.Save();
        _onRulesChanged();
        RefreshRulesList();
    }

    private void RefreshLiveInspector()
    {
        WindowContext ctx = WindowInspector.CaptureCurrentForeground();
        string fgProc = string.IsNullOrEmpty(ctx.ForegroundProcess) ? "(none)" : ctx.ForegroundProcess;
        string fgTitle = string.IsNullOrEmpty(ctx.ForegroundTitle) ? "(no title)" : ctx.ForegroundTitle;
        if (fgTitle.Length > 58) fgTitle = fgTitle[..55] + "...";

        _diagFgProcLabel.Text = $"Foreground Process: {fgProc}";
        _diagFgTitleLabel.Text = $"Window Title: {fgTitle}";
        _diagCursorLabel.Text = ctx.IsCursorInForegroundWindow
            ? $"Cursor Window: {ctx.CursorProcess} (Matches active window)"
            : $"Cursor Window: {ctx.CursorProcess} (Outside active window — sanitized)";
        _diagCursorLabel.ForeColor = ctx.IsCursorInForegroundWindow ? Theme.TextSecondary : Theme.SecondaryOrangeLight;

        AppRule? match = _settings.Rules
            .Where(r => r.Enabled && !string.IsNullOrWhiteSpace(r.ProcessName))
            .OrderBy(r => r.IsAnyWindow ? 1 : 0)
            .FirstOrDefault(r =>
                (r.IsAnyWindow || string.Equals(MouseHookService.NormalizeProcessName(r.ProcessName), ctx.ForegroundProcess, StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrWhiteSpace(r.TitleContains) || r.TitleContains.Trim() == AppRule.AnyWindowTarget || ctx.ForegroundTitle.Contains(r.TitleContains, StringComparison.OrdinalIgnoreCase)));

        _diagRuleMatchLabel.Text = match is not null
            ? $"Matched Rule: [{(match.IsAnyWindow ? "Any Window" : match.ProcessName)}] -> {match.GetActionSummary()}"
            : $"Matched Rule: None (Fallback: {(_hookService.IsEnabled ? "Block Global" : "Pass Through")})";
        _diagRuleMatchLabel.ForeColor = match is not null ? Theme.LimeBright : Theme.TextMuted;
    }

    private void OnDiagnosticLogged(HookDiagnosticEvent evt)
    {
        if (IsDisposed || !IsHandleCreated) return;
        BeginInvoke(() =>
        {
            string line = $"[{evt.Timestamp:HH:mm:ss}] FG={evt.ForegroundProcess} | Cursor={evt.CursorProcess} | {evt.Outcome}";
            _diagLogBox.Items.Insert(0, line);
            while (_diagLogBox.Items.Count > 60)
            {
                _diagLogBox.Items.RemoveAt(_diagLogBox.Items.Count - 1);
            }
        });
    }

    private void OnHookClickBlocked(long count)
    {
        if (IsDisposed || !IsHandleCreated) return;

        BeginInvoke(() =>
        {
            _blockedCounterLabel.Text = FormatCounters();
            if (Visible && _generalPage.Visible)
            {
                _testPadLabel.Text = $"Intercepted & blocked middle click! (Total: {count})";
                _testPadLabel.ForeColor = Theme.LimeBright;
                _testPad.BorderColor = Theme.Accent;
                _testPad.Invalidate();
            }
        });
    }

    private string FormatCounters() => $"Blocked: {_hookService.BlockedCount}  |  Actions: {_hookService.ActionFiredCount}";

    private void OnTestPadMouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Middle)
        {
            _testPadLabel.Text = "Middle click passed through (global blocking is OFF)";
            _testPadLabel.ForeColor = Theme.SecondaryOrangeLight;
            _testPad.BorderColor = Theme.SecondaryOrange;
            _testPad.Invalidate();
        }
    }

    private static void AddSettingRow(Panel parent, int top, string title, string description, ModernToggleSwitch toggle)
    {
        var titleLbl = new Label
        {
            Text = title,
            Font = Theme.BodyBoldFont,
            ForeColor = Theme.TextPrimary,
            AutoSize = true,
            Location = new Point(18, top)
        };

        var descLbl = new Label
        {
            Text = description,
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(18, top + 20)
        };

        toggle.Location = new Point(parent.Width - toggle.Width - 18, top + 7);
        parent.Controls.AddRange(new Control[] { titleLbl, descLbl, toggle });
    }

    private static void AddDivider(Panel parent, int top)
    {
        var divider = new Panel
        {
            BackColor = Theme.Border,
            Location = new Point(18, top),
            Size = new Size(parent.Width - 36, 1)
        };
        parent.Controls.Add(divider);
    }
}
