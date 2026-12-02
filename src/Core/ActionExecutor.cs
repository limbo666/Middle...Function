using System.Runtime.InteropServices;

namespace MiddleClickBlocker.Core;

public static class ActionExecutor
{
    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint WM_SYSCOMMAND = 0x0112;
    private static readonly IntPtr SC_MINIMIZE = new(0xF020);
    private static readonly IntPtr SC_MAXIMIZE = new(0xF030);
    private static readonly IntPtr SC_CLOSE = new(0xF060);
    private static readonly IntPtr SC_RESTORE = new(0xF120);

    public static void Execute(AppRule rule, IntPtr foregroundHwnd)
    {
        if (rule.ActionType == RuleActionType.KeyCombo)
        {
            SendKeyCombo(rule.Ctrl, rule.Shift, rule.Alt, rule.Win, rule.KeyCode);
            return;
        }

        ExecuteWindowsAction(rule.WindowsAction, foregroundHwnd);
    }

    private static void ExecuteWindowsAction(WindowsActionKind action, IntPtr hwnd)
    {
        switch (action)
        {
            case WindowsActionKind.CloseWindow:
            case WindowsActionKind.CloseWindowUnderMouse:
                if (hwnd != IntPtr.Zero) PostMessage(hwnd, WM_SYSCOMMAND, SC_CLOSE, IntPtr.Zero);
                break;
            case WindowsActionKind.MinimizeWindow:
            case WindowsActionKind.MinimizeWindowUnderMouse:
                if (hwnd != IntPtr.Zero) PostMessage(hwnd, WM_SYSCOMMAND, SC_MINIMIZE, IntPtr.Zero);
                break;
            case WindowsActionKind.MaximizeRestoreWindow:
            case WindowsActionKind.MaximizeRestoreWindowUnderMouse:
                if (hwnd != IntPtr.Zero)
                {
                    PostMessage(hwnd, WM_SYSCOMMAND, IsZoomed(hwnd) ? SC_RESTORE : SC_MAXIMIZE, IntPtr.Zero);
                }
                break;
            case WindowsActionKind.SwitchWindowAltTab:
                SendKeyCombo(false, false, true, false, Keys.Tab);
                break;
            case WindowsActionKind.TaskView:
                SendKeyCombo(false, false, false, true, Keys.Tab);
                break;
            case WindowsActionKind.ShowDesktop:
                SendKeyCombo(false, false, false, true, Keys.D);
                break;
            case WindowsActionKind.BrowserBack:
                SendKeyCombo(false, false, false, false, Keys.BrowserBack);
                break;
            case WindowsActionKind.BrowserForward:
                SendKeyCombo(false, false, false, false, Keys.BrowserForward);
                break;
            case WindowsActionKind.NewTab:
                SendKeyCombo(true, false, false, false, Keys.T);
                break;
            case WindowsActionKind.CloseTab:
                SendKeyCombo(true, false, false, false, Keys.W);
                break;
            case WindowsActionKind.Copy:
                SendKeyCombo(true, false, false, false, Keys.C);
                break;
            case WindowsActionKind.Paste:
                SendKeyCombo(true, false, false, false, Keys.V);
                break;
            case WindowsActionKind.Undo:
                SendKeyCombo(true, false, false, false, Keys.Z);
                break;
            case WindowsActionKind.PlayPauseMedia:
                SendKeyCombo(false, false, false, false, Keys.MediaPlayPause);
                break;
            case WindowsActionKind.VolumeMute:
                SendKeyCombo(false, false, false, false, Keys.VolumeMute);
                break;
            case WindowsActionKind.VolumeUp:
                SendKeyCombo(false, false, false, false, Keys.VolumeUp);
                break;
            case WindowsActionKind.VolumeDown:
                SendKeyCombo(false, false, false, false, Keys.VolumeDown);
                break;
            case WindowsActionKind.TaskManager:
                SendKeyCombo(true, true, false, false, Keys.Escape);
                break;
        }
    }

    public static void SendKeyCombo(bool ctrl, bool shift, bool alt, bool win, Keys key)
    {
        var keys = new List<ushort>();
        if (ctrl) keys.Add((ushort)Keys.LControlKey);
        if (shift) keys.Add((ushort)Keys.LShiftKey);
        if (alt) keys.Add((ushort)Keys.LMenu);
        if (win) keys.Add((ushort)Keys.LWin);
        if (key != Keys.None) keys.Add((ushort)(key & Keys.KeyCode));

        if (keys.Count == 0) return;

        var inputs = new List<INPUT>(keys.Count * 2);
        foreach (ushort vk in keys)
        {
            inputs.Add(CreateKeyInput(vk, keyUp: false));
        }
        for (int i = keys.Count - 1; i >= 0; i--)
        {
            inputs.Add(CreateKeyInput(keys[i], keyUp: true));
        }

        _ = SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
    }

    private static INPUT CreateKeyInput(ushort vk, bool keyUp)
    {
        uint flags = keyUp ? KEYEVENTF_KEYUP : 0;
        if (IsExtendedKey(vk)) flags |= KEYEVENTF_EXTENDEDKEY;

        return new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    wScan = 0,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };
    }

    private static bool IsExtendedKey(ushort vk) =>
        (Keys)vk is Keys.RControlKey or Keys.RMenu or Keys.LWin or Keys.RWin
            or Keys.Insert or Keys.Delete or Keys.Home or Keys.End
            or Keys.PageUp or Keys.PageDown or Keys.Left or Keys.Right or Keys.Up or Keys.Down
            or Keys.BrowserBack or Keys.BrowserForward or Keys.MediaPlayPause
            or Keys.VolumeMute or Keys.VolumeUp or Keys.VolumeDown;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr hWnd);
}
