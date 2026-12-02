using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MiddleClickBlocker.Core;

public sealed record HookDiagnosticEvent(
    DateTime Timestamp,
    string ForegroundProcess,
    string ForegroundTitle,
    string CursorProcess,
    string Outcome,
    bool WasBlocked);

/// <summary>
/// Installs a Win32 low-level mouse hook (WH_MOUSE_LL) to intercept middle mouse clicks,
/// evaluate sanitized per-window replacement rules, or swallow clicks globally.
/// </summary>
public sealed class MouseHookService : IDisposable
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int WM_MBUTTONUP = 0x0208;
    private const int WM_MBUTTONDBLCLK = 0x0209;

    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    private readonly LowLevelMouseProc _hookCallback;
    private readonly object _rulesLock = new();
    private List<AppRule> _rules = new();
    private IntPtr _hookHandle = IntPtr.Zero;
    private bool _globalBlockingEnabled;
    private bool _swallowNextUp;
    private long _blockedCount;
    private long _actionFiredCount;
    private bool _disposed;

    public event Action<long>? ClickBlocked;
    public event Action<bool>? StateChanged;
    public event Action<HookDiagnosticEvent>? DiagnosticLogged;

    public bool IsEnabled => _globalBlockingEnabled;
    public bool IsHookInstalled => _hookHandle != IntPtr.Zero;
    public long BlockedCount => Interlocked.Read(ref _blockedCount);
    public long ActionFiredCount => Interlocked.Read(ref _actionFiredCount);

    public MouseHookService()
    {
        _hookCallback = HookCallback;
    }

    public void UpdateRules(IEnumerable<AppRule> rules)
    {
        lock (_rulesLock)
        {
            // Specific app rules always take priority over Any Window (*) global rules.
            _rules = rules
                .Where(r => r.Enabled && !string.IsNullOrWhiteSpace(r.ProcessName))
                .OrderBy(r => r.IsAnyWindow ? 1 : 0)
                .ToList();
        }
        RefreshHookInstallation();
    }

    public void SetEnabled(bool enable)
    {
        if (_disposed) return;
        _globalBlockingEnabled = enable;
        RefreshHookInstallation();
        StateChanged?.Invoke(enable);
    }

    private void RefreshHookInstallation()
    {
        bool needHook;
        lock (_rulesLock)
        {
            needHook = _globalBlockingEnabled || _rules.Count > 0;
        }

        if (needHook && _hookHandle == IntPtr.Zero)
        {
            using var currentProcess = Process.GetCurrentProcess();
            using var currentModule = currentProcess.MainModule;
            IntPtr moduleHandle = GetModuleHandle(currentModule?.ModuleName);

            _hookHandle = SetWindowsHookEx(WH_MOUSE_LL, _hookCallback, moduleHandle, 0);
            if (_hookHandle == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                throw new InvalidOperationException($"Failed to install low-level mouse hook (Win32 error {error}).");
            }
        }
        else if (!needHook && _hookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
            _swallowNextUp = false;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            if (msg == WM_MBUTTONDOWN)
            {
                return HandleMiddleButtonDown(lParam);
            }
            if (msg is WM_MBUTTONUP or WM_MBUTTONDBLCLK)
            {
                if (_swallowNextUp)
                {
                    if (msg == WM_MBUTTONUP) _swallowNextUp = false;
                    return (IntPtr)1;
                }
            }
        }

        return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private IntPtr HandleMiddleButtonDown(IntPtr lParam)
    {
        var hookStruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
        WindowContext ctx = WindowInspector.CaptureAt(hookStruct.pt.X, hookStruct.pt.Y);

        AppRule? matchedRule = FindMatchingRule(ctx);
        if (matchedRule is not null)
        {
            bool underMouse = matchedRule.IsUnderMouseAction;

            // Never fire synthetic actions on our own settings/diagnostics window.
            if (underMouse ? ctx.IsCursorSelf : ctx.IsSelfProcess)
            {
                return FallbackGlobalDecision(ctx, lParam, "Self window (rules bypassed)");
            }

            if (underMouse)
            {
                // Sanitization for under-mouse actions: never target Desktop or Taskbar.
                if (ctx.CursorRootHwnd == IntPtr.Zero || ctx.IsCursorOnSystemShell)
                {
                    return FallbackGlobalDecision(ctx, lParam, "Sanitized: cursor on desktop/taskbar");
                }
            }
            else if (!ctx.IsCursorInForegroundWindow)
            {
                // Always sanitized for active-window actions: cursor must be inside the focused window.
                return FallbackGlobalDecision(ctx, lParam, $"Sanitized: cursor in '{ctx.CursorProcess}', active is '{ctx.ForegroundProcess}'");
            }

            if (matchedRule.ActionType == RuleActionType.WindowsAction &&
                matchedRule.WindowsAction == WindowsActionKind.PassThrough)
            {
                _swallowNextUp = false;
                LogDiagnostic(ctx, $"Rule [{matchedRule.ProcessName}]: Pass Through", wasBlocked: false);
                return CallNextHookEx(_hookHandle, 0, (IntPtr)WM_MBUTTONDOWN, lParam);
            }

            _swallowNextUp = true;
            long count = Interlocked.Increment(ref _blockedCount);
            ClickBlocked?.Invoke(count);

            if (!(matchedRule.ActionType == RuleActionType.WindowsAction &&
                  matchedRule.WindowsAction == WindowsActionKind.BlockOnly))
            {
                Interlocked.Increment(ref _actionFiredCount);
                IntPtr targetHwnd = underMouse ? ctx.CursorRootHwnd : ctx.ForegroundHwnd;
                // Execute outside the WH_MOUSE_LL callback so Windows never times out the hook.
                ThreadPool.QueueUserWorkItem(_ => ActionExecutor.Execute(matchedRule, targetHwnd));
                string targetProc = underMouse ? ctx.CursorProcess : ctx.ForegroundProcess;
                LogDiagnostic(ctx, $"Fired [{matchedRule.ProcessName}] on '{targetProc}' -> {matchedRule.GetActionSummary()}", wasBlocked: true);
            }
            else
            {
                LogDiagnostic(ctx, $"Rule [{matchedRule.ProcessName}]: Blocked", wasBlocked: true);
            }

            return (IntPtr)1;
        }

        return FallbackGlobalDecision(ctx, lParam, null);
    }

    private IntPtr FallbackGlobalDecision(WindowContext ctx, IntPtr lParam, string? reasonPrefix)
    {
        if (_globalBlockingEnabled)
        {
            _swallowNextUp = true;
            long count = Interlocked.Increment(ref _blockedCount);
            ClickBlocked?.Invoke(count);
            string msg = reasonPrefix is null ? "Blocked (Global)" : $"{reasonPrefix} -> Blocked (Global)";
            LogDiagnostic(ctx, msg, wasBlocked: true);
            return (IntPtr)1;
        }

        _swallowNextUp = false;
        string passMsg = reasonPrefix is null ? "Passed Through (Global OFF)" : $"{reasonPrefix} -> Passed Through";
        LogDiagnostic(ctx, passMsg, wasBlocked: false);
        return CallNextHookEx(_hookHandle, 0, (IntPtr)WM_MBUTTONDOWN, lParam);
    }

    private AppRule? FindMatchingRule(WindowContext ctx)
    {
        lock (_rulesLock)
        {
            foreach (AppRule rule in _rules)
            {
                string targetProc = rule.IsUnderMouseAction ? ctx.CursorProcess : ctx.ForegroundProcess;
                if (string.IsNullOrEmpty(targetProc)) continue;

                if (!rule.IsAnyWindow)
                {
                    string ruleProc = NormalizeProcessName(rule.ProcessName);
                    if (!string.Equals(ruleProc, targetProc, StringComparison.OrdinalIgnoreCase))
                        continue;
                }

                if (!rule.IsUnderMouseAction &&
                    !string.IsNullOrWhiteSpace(rule.TitleContains) &&
                    rule.TitleContains.Trim() != AppRule.AnyWindowTarget &&
                    !ctx.ForegroundTitle.Contains(rule.TitleContains, StringComparison.OrdinalIgnoreCase))
                    continue;

                return rule;
            }
        }

        return null;
    }

    public static string NormalizeProcessName(string name)
    {
        string trimmed = name.Trim();
        return trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? trimmed[..^4]
            : trimmed;
    }

    private void LogDiagnostic(WindowContext ctx, string outcome, bool wasBlocked)
    {
        DiagnosticLogged?.Invoke(new HookDiagnosticEvent(
            DateTime.Now,
            string.IsNullOrEmpty(ctx.ForegroundProcess) ? "(none)" : ctx.ForegroundProcess,
            ctx.ForegroundTitle,
            string.IsNullOrEmpty(ctx.CursorProcess) ? "(none)" : ctx.CursorProcess,
            outcome,
            wasBlocked));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_hookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public WindowInspector.POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
