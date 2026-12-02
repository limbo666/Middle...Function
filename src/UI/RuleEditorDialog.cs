using MiddleClickBlocker.Core;

namespace MiddleClickBlocker.UI;

public sealed class RuleEditorDialog : Form
{
    private readonly CheckBox _anyWindowCheck;
    private readonly TextBox _processBox;
    private readonly ModernButton _pickRunningBtn;
    private readonly ModernButton _browseBtn;
    private readonly TextBox _titleBox;
    private readonly RadioButton _keyComboRadio;
    private readonly RadioButton _winActionRadio;
    private readonly Panel _keyComboPanel;
    private readonly Panel _winActionPanel;
    private readonly TextBox _hotkeyPreviewBox;
    private readonly ModernButton _recordButton;
    private readonly CheckBox _winKeyCheck;
    private readonly ComboBox _winActionCombo;
    private readonly CheckBox _enabledCheck;

    private bool _isRecording;
    private Keys _capturedKey = Keys.None;
    private bool _capturedCtrl;
    private bool _capturedShift;
    private bool _capturedAlt;

    public AppRule Rule { get; }

    public RuleEditorDialog(AppRule? existingRule = null)
    {
        Rule = existingRule is null
            ? new AppRule()
            : new AppRule
            {
                Id = existingRule.Id,
                Enabled = existingRule.Enabled,
                ProcessName = existingRule.ProcessName,
                TitleContains = existingRule.TitleContains,
                RequireCursorInActiveWindow = existingRule.RequireCursorInActiveWindow,
                ActionType = existingRule.ActionType,
                KeyCode = existingRule.KeyCode,
                Ctrl = existingRule.Ctrl,
                Shift = existingRule.Shift,
                Alt = existingRule.Alt,
                Win = existingRule.Win,
                WindowsAction = existingRule.WindowsAction
            };

        Text = existingRule is null ? "Add App Rule" : "Edit App Rule";
        ClientSize = new Size(490, 472);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;
        ForeColor = Theme.TextPrimary;
        Font = Theme.BodyFont;
        Icon = TrayIconFactory.LoadAppIcon();
        KeyPreview = true;

        // Target Program Card
        var targetCard = new RoundedCardPanel
        {
            Location = new Point(20, 16),
            Size = new Size(450, 174)
        };

        _anyWindowCheck = new CheckBox
        {
            Text = "Apply to ANY active window (Global rule)",
            Location = new Point(16, 12),
            AutoSize = true,
            ForeColor = Theme.LimeBright,
            Font = Theme.CaptionFont,
            Checked = Rule.IsAnyWindow
        };

        var procLbl = new Label
        {
            Text = "Target Program (process name e.g. chrome, or * for ANY window)",
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(16, 38)
        };

        _processBox = new TextBox
        {
            Location = new Point(16, 60),
            Size = new Size(210, 27),
            BackColor = Theme.CardElevated,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Text = Rule.ProcessName
        };

        _pickRunningBtn = new ModernButton
        {
            Text = "Running Apps...",
            Location = new Point(234, 58),
            Size = new Size(116, 30),
            Font = Theme.CaptionFont
        };
        _pickRunningBtn.Click += (_, _) => ShowRunningAppsMenu(_pickRunningBtn);

        _browseBtn = new ModernButton
        {
            Text = "Browse...",
            Location = new Point(356, 58),
            Size = new Size(78, 30),
            Font = Theme.CaptionFont
        };
        _browseBtn.Click += (_, _) => BrowseForExe();

        var titleLbl = new Label
        {
            Text = "Window Title Contains (optional — empty or * for any title)",
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(16, 102)
        };

        _titleBox = new TextBox
        {
            Location = new Point(16, 124),
            Size = new Size(418, 27),
            BackColor = Theme.CardElevated,
            ForeColor = Theme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle,
            Text = Rule.TitleContains
        };

        _anyWindowCheck.CheckedChanged += (_, _) => UpdateTargetMode();

        targetCard.Controls.AddRange(new Control[]
        {
            _anyWindowCheck, procLbl, _processBox, _pickRunningBtn, _browseBtn, titleLbl, _titleBox
        });

        // Action Card
        var actionCard = new RoundedCardPanel
        {
            Location = new Point(20, 204),
            Size = new Size(450, 160)
        };

        _keyComboRadio = new RadioButton
        {
            Text = "Key / Key Combination",
            Location = new Point(16, 14),
            AutoSize = true,
            ForeColor = Theme.TextPrimary,
            Checked = Rule.ActionType == RuleActionType.KeyCombo
        };
        _winActionRadio = new RadioButton
        {
            Text = "Windows Action",
            Location = new Point(210, 14),
            AutoSize = true,
            ForeColor = Theme.TextPrimary,
            Checked = Rule.ActionType == RuleActionType.WindowsAction
        };

        _keyComboPanel = new Panel
        {
            Location = new Point(16, 46),
            Size = new Size(418, 100),
            BackColor = Theme.CardSurface
        };

        _hotkeyPreviewBox = new TextBox
        {
            Location = new Point(0, 8),
            Size = new Size(234, 30),
            ReadOnly = true,
            BackColor = Theme.CardElevated,
            ForeColor = Theme.LimeBright,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Center,
            Font = Theme.BodyBoldFont
        };

        _recordButton = new ModernButton
        {
            Text = "Record Key Combination",
            Location = new Point(242, 6),
            Size = new Size(176, 32),
            Font = Theme.CaptionFont
        };
        _recordButton.Click += (_, _) => ToggleRecording();

        _winKeyCheck = new CheckBox
        {
            Text = "Include Win key modifier",
            Location = new Point(2, 52),
            AutoSize = true,
            ForeColor = Theme.TextSecondary,
            Checked = Rule.Win
        };

        var hintLbl = new Label
        {
            Text = "Click 'Record Key Combination' and press one key or shortcut (e.g. Ctrl+W).",
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            Location = new Point(0, 78)
        };

        _keyComboPanel.Controls.AddRange(new Control[]
        {
            _hotkeyPreviewBox, _recordButton, _winKeyCheck, hintLbl
        });

        _winActionPanel = new Panel
        {
            Location = new Point(16, 46),
            Size = new Size(418, 100),
            BackColor = Theme.CardSurface
        };

        var actionLbl = new Label
        {
            Text = "Select Windows / System Action:",
            Font = Theme.CaptionFont,
            ForeColor = Theme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 8)
        };

        _winActionCombo = new ComboBox
        {
            Location = new Point(0, 32),
            Size = new Size(418, 30),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Theme.CardElevated,
            ForeColor = Theme.TextPrimary,
            FlatStyle = FlatStyle.Flat
        };

        foreach (WindowsActionKind kind in Enum.GetValues<WindowsActionKind>())
        {
            _winActionCombo.Items.Add(new ActionChoice(kind, AppRule.FormatWindowsAction(kind)));
        }
        _winActionCombo.SelectedIndex = Math.Max(0, Array.IndexOf(Enum.GetValues<WindowsActionKind>(), Rule.WindowsAction));

        _winActionPanel.Controls.AddRange(new Control[] { actionLbl, _winActionCombo });

        actionCard.Controls.AddRange(new Control[]
        {
            _keyComboRadio, _winActionRadio, _keyComboPanel, _winActionPanel
        });

        _keyComboRadio.CheckedChanged += (_, _) => UpdateActionPanels();
        _winActionRadio.CheckedChanged += (_, _) => UpdateActionPanels();

        // State & Footer
        _enabledCheck = new CheckBox
        {
            Text = "Rule enabled",
            Location = new Point(24, 376),
            AutoSize = true,
            ForeColor = Theme.TextSecondary,
            Checked = Rule.Enabled
        };

        var cancelBtn = new ModernButton
        {
            Text = "Cancel",
            Location = new Point(244, 418),
            Size = new Size(106, 36)
        };
        cancelBtn.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        var saveBtn = new ModernButton
        {
            Text = "Save Rule",
            IsPrimary = true,
            Location = new Point(362, 418),
            Size = new Size(108, 36)
        };
        saveBtn.Click += (_, _) => SaveAndClose();

        Controls.AddRange(new Control[]
        {
            targetCard, actionCard, _enabledCheck, cancelBtn, saveBtn
        });

        _capturedKey = Rule.KeyCode;
        _capturedCtrl = Rule.Ctrl;
        _capturedShift = Rule.Shift;
        _capturedAlt = Rule.Alt;
        RefreshHotkeyPreview();
        UpdateActionPanels();
        UpdateTargetMode();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.EnableDarkTitleBar(this);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_isRecording)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin)
            {
                return true;
            }

            _capturedCtrl = (keyData & Keys.Control) == Keys.Control;
            _capturedShift = (keyData & Keys.Shift) == Keys.Shift;
            _capturedAlt = (keyData & Keys.Alt) == Keys.Alt;
            _capturedKey = key;
            _isRecording = false;
            _recordButton.Text = "Record Key Combination";
            RefreshHotkeyPreview();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ToggleRecording()
    {
        _isRecording = !_isRecording;
        if (_isRecording)
        {
            _recordButton.Text = "Listening...";
            _hotkeyPreviewBox.ForeColor = Theme.SecondaryOrangeLight;
            _hotkeyPreviewBox.Text = "Press a key or shortcut...";
            Focus();
        }
        else
        {
            _recordButton.Text = "Record Key Combination";
            RefreshHotkeyPreview();
        }
    }

    private void RefreshHotkeyPreview()
    {
        _hotkeyPreviewBox.ForeColor = Theme.LimeBright;
        var parts = new List<string>();
        if (_capturedCtrl) parts.Add("Ctrl");
        if (_capturedShift) parts.Add("Shift");
        if (_capturedAlt) parts.Add("Alt");
        if (_winKeyCheck.Checked) parts.Add("Win");
        if (_capturedKey != Keys.None) parts.Add(_capturedKey.ToString());
        _hotkeyPreviewBox.Text = parts.Count > 0 ? string.Join(" + ", parts) : "(Click Record Key Combination)";
    }

    private void UpdateTargetMode()
    {
        bool anyWindow = _anyWindowCheck.Checked;
        _processBox.Enabled = !anyWindow;
        _pickRunningBtn.Enabled = !anyWindow;
        _browseBtn.Enabled = !anyWindow;

        if (anyWindow)
        {
            _processBox.Text = AppRule.AnyWindowTarget;
        }
        else if (_processBox.Text.Trim() == AppRule.AnyWindowTarget)
        {
            _processBox.Text = string.Empty;
        }
    }

    private void UpdateActionPanels()
    {
        bool isCombo = _keyComboRadio.Checked;
        _keyComboPanel.Visible = isCombo;
        _winActionPanel.Visible = !isCombo;
    }

    private void ShowRunningAppsMenu(Control anchor)
    {
        List<RunningAppInfo> apps = WindowInspector.GetRunningWindowedApps();
        var menu = new ContextMenuStrip
        {
            Renderer = new DarkMenuRenderer(),
            ShowImageMargin = false,
            Font = Theme.CaptionFont
        };

        if (apps.Count == 0)
        {
            menu.Items.Add(new ToolStripMenuItem("(No windowed apps detected)") { Enabled = false });
        }
        else
        {
            foreach (RunningAppInfo app in apps)
            {
                var item = new ToolStripMenuItem(app.ToString());
                item.Click += (_, _) => _processBox.Text = app.ProcessName;
                menu.Items.Add(item);
            }
        }

        menu.Show(anchor, new Point(0, anchor.Height));
    }

    private void BrowseForExe()
    {
        using var dlg = new OpenFileDialog
        {
            Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*",
            Title = "Select Target Program"
        };

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _processBox.Text = Path.GetFileNameWithoutExtension(dlg.FileName);
        }
    }

    private void SaveAndClose()
    {
        string proc = _anyWindowCheck.Checked
            ? AppRule.AnyWindowTarget
            : MouseHookService.NormalizeProcessName(_processBox.Text);
        if (string.IsNullOrWhiteSpace(proc))
        {
            MessageBox.Show(this, "Please specify a target program process name (e.g. chrome).",
                "Missing Target Program", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_keyComboRadio.Checked && _capturedKey == Keys.None)
        {
            MessageBox.Show(this, "Please record a key or key combination.",
                "Missing Key", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        Rule.ProcessName = proc;
        Rule.TitleContains = _titleBox.Text.Trim();
        Rule.RequireCursorInActiveWindow = true;
        Rule.Enabled = _enabledCheck.Checked;
        Rule.ActionType = _keyComboRadio.Checked ? RuleActionType.KeyCombo : RuleActionType.WindowsAction;
        Rule.KeyCode = _capturedKey;
        Rule.Ctrl = _capturedCtrl;
        Rule.Shift = _capturedShift;
        Rule.Alt = _capturedAlt;
        Rule.Win = _winKeyCheck.Checked;

        if (_winActionCombo.SelectedItem is ActionChoice choice)
        {
            Rule.WindowsAction = choice.Kind;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record ActionChoice(WindowsActionKind Kind, string Label)
    {
        public override string ToString() => Label;
    }
}
