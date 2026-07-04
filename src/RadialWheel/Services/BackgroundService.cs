using System.Runtime.InteropServices;

namespace RadialWheel.Services;

/// <summary>
/// Runs tray icon + keyboard hook on a single dedicated thread
/// with a native Win32 GetMessage/DispatchMessage loop.
/// Proven to work (see TestHook).
/// </summary>
public sealed class BackgroundService : IDisposable
{
    private readonly WinFormsKeys _triggerKey;
    private readonly int _holdDurationMs;
    private readonly HashSet<string> _excludedProcesses;
    private Thread? _thread;
    private uint _threadId;

    private IntPtr _hookId;

    private volatile bool _isKeyDown;
    private volatile bool _wheelTriggered;
    private CancellationTokenSource? _holdCts;
    private readonly object _lock = new();

    public event Action? WheelSummoned;
    public event Action? WheelDismissed;

    public BackgroundService(HashSet<string>? excludedProcesses = null,
        WinFormsKeys triggerKey = WinFormsKeys.CapsLock, int holdDurationMs = 500)
    {
        _triggerKey = triggerKey;
        _holdDurationMs = holdDurationMs;
        _excludedProcesses = excludedProcesses ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    public void Start()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "BgSvc" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    private void Run()
    {
        _threadId = GetCurrentThreadId();

        // Install keyboard hook
        _hookId = SetWindowsHookEx(13, HookProc, IntPtr.Zero, 0); // WH_KEYBOARD_LL

        // Message loop
        MSG msg;
        while (GetMessage(out msg, IntPtr.Zero, 0, 0) > 0)
        {
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        if (_hookId != IntPtr.Zero) UnhookWindowsHookEx(_hookId);
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int vk = Marshal.ReadInt32(lParam);
            int flags = Marshal.ReadInt32(lParam, 8);
            if ((flags & 0x10) != 0) return CallNextHookEx(_hookId, nCode, wParam, lParam);

            if (vk == (int)_triggerKey)
            {
                bool down = wParam == (IntPtr)0x100 || wParam == (IntPtr)0x104;
                bool up = wParam == (IntPtr)0x101 || wParam == (IntPtr)0x105;
                lock (_lock)
                {
                    if (down && !_isKeyDown)
                    {
                        // Skip if foreground app is excluded (games, movies, etc.)
                        if (IsForegroundExcluded()) return CallNextHookEx(_hookId, nCode, wParam, lParam);

                        _isKeyDown = true;
                        _wheelTriggered = false;
                        StartTimer();
                    }
                    else if (up)
                    {
                        _isKeyDown = false;
                        CancelTimer();
                        if (_wheelTriggered)
                        {
                            _wheelTriggered = false;
                            WheelDismissed?.Invoke();
                        }
                    }
                }
            }
        }
        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private void StartTimer()
    {
        CancelTimer();
        _holdCts = new CancellationTokenSource();
        var t = _holdCts.Token;
        Task.Delay(_holdDurationMs, t).ContinueWith(_ =>
        {
            if (t.IsCancellationRequested) return;
            lock (_lock)
            {
                if (_isKeyDown && !_wheelTriggered)
                {
                    _wheelTriggered = true;
                    WheelSummoned?.Invoke();
                    // Undo the CapsLock toggle that happened on key-down
                    keybd_event(0x14, 0x3A, 0, UIntPtr.Zero);
                    keybd_event(0x14, 0x3A, 2, UIntPtr.Zero);
                }
            }
        }, TaskScheduler.Default);
    }
    private void CancelTimer() { _holdCts?.Cancel(); _holdCts?.Dispose(); _holdCts = null; }

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    private bool IsForegroundExcluded()
    {
        if (_excludedProcesses.Count == 0) return false;
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return false;
            GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == 0) return false;
            using var proc = System.Diagnostics.Process.GetProcessById((int)pid);
            return _excludedProcesses.Contains(proc.ProcessName);
        }
        catch { return false; }
    }

    public void Dispose()
    {
        lock (_lock) { _isKeyDown = false; _wheelTriggered = false; }
        CancelTimer();
        if (_threadId != 0) PostThreadMessage(_threadId, 0x0012, UIntPtr.Zero, IntPtr.Zero);
    }

    // P/Invoke (hook thread only)
    delegate IntPtr HookDel(int n, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr hwnd; public int message; public IntPtr wParam; public IntPtr lParam; public int time; public int pt_x; public int pt_y; }

    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookDel fn, IntPtr mod, uint tid);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int c, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint min, uint max);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint tid, uint msg, UIntPtr w, IntPtr l);
}
