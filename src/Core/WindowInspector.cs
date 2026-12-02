using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace MiddleClickBlocker.Core;

public readonly record struct WindowContext(
    IntPtr ForegroundHwnd,
    string ForegroundProcess,
    string ForegroundTitle,
    IntPtr CursorRootHwnd,
    string CursorProcess,
    bool IsCursorInForegroundWindow,
    bool IsSelfProcess,
    bool IsCursorSelf,
    bool IsCursorOnSystemShell);

public readonly record struct RunningAppInfo(string ProcessName, string WindowTitle)
{
    public override string ToString() =>
        string.IsNullOrWhiteSpace(WindowTitle)
            ? ProcessName
            : $"{ProcessName} — {WindowTitle}";
}

public static class WindowInspector
{
    private const uint GA_ROOT = 2;
    private static readonly int CurrentPid = Environment.ProcessId;

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    public static WindowContext CaptureAt(int screenX, int screenY)
    {
        IntPtr fgHwnd = GetForegroundWindow();
        string fgProc = GetProcessName(fgHwnd, out int fgPid);
        string fgTitle = GetWindowTitle(fgHwnd);

        IntPtr cursorHwnd = WindowFromPoint(new POINT { X = screenX, Y = screenY });
        IntPtr cursorRoot = cursorHwnd != IntPtr.Zero ? GetAncestor(cursorHwnd, GA_ROOT) : IntPtr.Zero;
        if (cursorRoot == IntPtr.Zero) cursorRoot = cursorHwnd;

        string cursorProc = GetProcessName(cursorRoot, out int cursorPid);
        string cursorClass = GetWindowClassName(cursorRoot);

        bool sameWindow = fgHwnd != IntPtr.Zero && cursorRoot == fgHwnd;
        bool isSelf = fgPid == CurrentPid;
        bool isCursorSelf = cursorPid == CurrentPid;
        bool isShell = cursorClass is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Progman" or "WorkerW";

        return new WindowContext(
            fgHwnd,
            fgProc,
            fgTitle,
            cursorRoot,
            cursorProc,
            sameWindow,
            isSelf,
            isCursorSelf,
            isShell);
    }

    public static WindowContext CaptureCurrentForeground()
    {
        GetCursorPos(out POINT pt);
        return CaptureAt(pt.X, pt.Y);
    }

    public static List<RunningAppInfo> GetRunningWindowedApps()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<RunningAppInfo>();

        foreach (Process proc in Process.GetProcesses())
        {
            try
            {
                if (proc.Id == CurrentPid) continue;
                if (proc.MainWindowHandle == IntPtr.Zero) continue;
                string title = proc.MainWindowTitle;
                if (string.IsNullOrWhiteSpace(title)) continue;
                if (!seen.Add(proc.ProcessName)) continue;

                string shortTitle = title.Length > 50 ? title[..47] + "..." : title;
                list.Add(new RunningAppInfo(proc.ProcessName, shortTitle));
            }
            catch
            {
                // Ignore protected system processes.
            }
            finally
            {
                proc.Dispose();
            }
        }

        list.Sort((a, b) => string.Compare(a.ProcessName, b.ProcessName, StringComparison.OrdinalIgnoreCase));
        return list;
    }

    private static string GetProcessName(IntPtr hwnd, out int pid)
    {
        pid = 0;
        if (hwnd == IntPtr.Zero) return string.Empty;

        _ = GetWindowThreadProcessId(hwnd, out uint rawPid);
        pid = (int)rawPid;
        if (pid <= 0) return string.Empty;

        try
        {
            using Process proc = Process.GetProcessById(pid);
            return proc.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string GetWindowTitle(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return string.Empty;
        int len = GetWindowTextLength(hwnd);
        if (len <= 0) return string.Empty;
        var sb = new StringBuilder(len + 1);
        _ = GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string GetWindowClassName(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return string.Empty;
        var sb = new StringBuilder(128);
        int len = GetClassName(hwnd, sb, sb.Capacity);
        return len > 0 ? sb.ToString() : string.Empty;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT point);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);
}
