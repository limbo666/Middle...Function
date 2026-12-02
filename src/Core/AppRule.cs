namespace MiddleClickBlocker.Core;

public enum RuleActionType
{
    KeyCombo,
    WindowsAction
}

public enum WindowsActionKind
{
    CloseWindow,
    MinimizeWindow,
    MaximizeRestoreWindow,
    CloseWindowUnderMouse,
    MinimizeWindowUnderMouse,
    MaximizeRestoreWindowUnderMouse,
    SwitchWindowAltTab,
    TaskView,
    ShowDesktop,
    BrowserBack,
    BrowserForward,
    NewTab,
    CloseTab,
    Copy,
    Paste,
    Undo,
    PlayPauseMedia,
    VolumeMute,
    VolumeUp,
    VolumeDown,
    TaskManager,
    PassThrough,
    BlockOnly
}

public sealed class AppRule
{
    public const string AnyWindowTarget = "*";

    public Guid Id { get; set; } = Guid.NewGuid();
    public bool Enabled { get; set; } = true;
    public string ProcessName { get; set; } = string.Empty;
    public string TitleContains { get; set; } = string.Empty;
    public bool RequireCursorInActiveWindow { get; set; } = true;
    public RuleActionType ActionType { get; set; } = RuleActionType.KeyCombo;

    public bool IsAnyWindow => string.Equals(ProcessName.Trim(), AnyWindowTarget, StringComparison.Ordinal);

    public bool IsUnderMouseAction =>
        ActionType == RuleActionType.WindowsAction &&
        WindowsAction is WindowsActionKind.CloseWindowUnderMouse
            or WindowsActionKind.MinimizeWindowUnderMouse
            or WindowsActionKind.MaximizeRestoreWindowUnderMouse;

    // KeyCombo settings
    public Keys KeyCode { get; set; } = Keys.None;
    public bool Ctrl { get; set; }
    public bool Shift { get; set; }
    public bool Alt { get; set; }
    public bool Win { get; set; }

    // WindowsAction settings
    public WindowsActionKind WindowsAction { get; set; } = WindowsActionKind.CloseTab;

    public string GetActionSummary()
    {
        if (ActionType == RuleActionType.WindowsAction)
        {
            return FormatWindowsAction(WindowsAction);
        }

        var parts = new List<string>();
        if (Ctrl) parts.Add("Ctrl");
        if (Shift) parts.Add("Shift");
        if (Alt) parts.Add("Alt");
        if (Win) parts.Add("Win");
        if (KeyCode != Keys.None) parts.Add(KeyCode.ToString());
        return parts.Count > 0 ? string.Join(" + ", parts) : "(No key set)";
    }

    public static string FormatWindowsAction(WindowsActionKind kind) => kind switch
    {
        WindowsActionKind.CloseWindow => "Close Active Window",
        WindowsActionKind.MinimizeWindow => "Minimize Active Window",
        WindowsActionKind.MaximizeRestoreWindow => "Maximize / Restore Active Window",
        WindowsActionKind.CloseWindowUnderMouse => "Close Window Under Mouse (Even Inactive)",
        WindowsActionKind.MinimizeWindowUnderMouse => "Minimize Window Under Mouse (Even Inactive)",
        WindowsActionKind.MaximizeRestoreWindowUnderMouse => "Maximize / Restore Window Under Mouse (Even Inactive)",
        WindowsActionKind.SwitchWindowAltTab => "Switch Window (Alt+Tab)",
        WindowsActionKind.TaskView => "Task View (Win+Tab)",
        WindowsActionKind.ShowDesktop => "Show Desktop (Win+D)",
        WindowsActionKind.BrowserBack => "Browser Back",
        WindowsActionKind.BrowserForward => "Browser Forward",
        WindowsActionKind.NewTab => "New Tab (Ctrl+T)",
        WindowsActionKind.CloseTab => "Close Tab (Ctrl+W)",
        WindowsActionKind.Copy => "Copy (Ctrl+C)",
        WindowsActionKind.Paste => "Paste (Ctrl+V)",
        WindowsActionKind.Undo => "Undo (Ctrl+Z)",
        WindowsActionKind.PlayPauseMedia => "Play / Pause Media",
        WindowsActionKind.VolumeMute => "Volume Mute",
        WindowsActionKind.VolumeUp => "Volume Up",
        WindowsActionKind.VolumeDown => "Volume Down",
        WindowsActionKind.TaskManager => "Task Manager (Ctrl+Shift+Esc)",
        WindowsActionKind.PassThrough => "Allow Middle Click (Pass Through)",
        WindowsActionKind.BlockOnly => "Block Middle Click",
        _ => kind.ToString()
    };
}
