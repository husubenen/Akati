using System.Runtime.InteropServices;
using System.Windows.Interop;
using RadialWheel.Services;
using RadialWheel.Views;

namespace RadialWheel;

public partial class App : Application
{
    private BackgroundService? _bgService;
    private MainViewModel? _viewModel;
    private MainWindow? _mainWindow;
    private bool _trayAdded;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var configService = new ConfigService();
        var config = configService.Load();
        configService.Save(config);

        var iconService = new IconExtractionService();
        var launchService = new ProcessLaunchService();
        _viewModel = new MainViewModel(configService, launchService, iconService);

        _mainWindow = new MainWindow(_viewModel);
        new WindowInteropHelper(_mainWindow).EnsureHandle();
        var hwnd = new WindowInteropHelper(_mainWindow).Handle;

        // Add tray icon on the WPF main window HWND
        CreateTrayIcon(hwnd);

        _bgService = new BackgroundService(
            excludedProcesses: new HashSet<string>(config.ExcludedProcesses, StringComparer.OrdinalIgnoreCase),
            WinFormsKeys.CapsLock, config.LongPressDurationMs);

        _bgService.WheelSummoned += () => Dispatcher.InvokeAsync(() => _viewModel?.ShowWheelCommand.Execute(null));
        _bgService.WheelDismissed += () => Dispatcher.InvokeAsync(() =>
        {
            _mainWindow?.HandleRelease();
            _viewModel?.HideWheelCommand.Execute(null);
        });
        _bgService.Start();

        MainWindow = _mainWindow;
    }

    // ── Tray icon on WPF thread (uses HwndSource for messages) ──
    private void CreateTrayIcon(IntPtr hwnd)
    {
        var hIcon = CreateAkatiIcon();
        var nid = new NativeMethods.NOTIFYICONDATA
        {
            cbSize = Marshal.SizeOf<NativeMethods.NOTIFYICONDATA>(),
            hWnd = hwnd, uID = 1,
            uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP,
            uCallbackMessage = 0x8001,
            hIcon = hIcon,
            szTip = "Akati"
        };
        _trayAdded = NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_ADD, ref nid);

        // Hook WPF's WndProc to receive tray callbacks
        var source = HwndSource.FromHwnd(hwnd);
        source?.AddHook(TrayWndProcHook);
    }

    private IntPtr TrayWndProcHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == 0x8001)
        {
            int l = lParam.ToInt32();
            // Only respond to WM_RBUTTONUP (not WM_RBUTTONDOWN to avoid double-fire)
            if (l == 0x205) { ShowTrayMenu(); handled = true; }
        }
        return IntPtr.Zero;
    }

    private void ShowTrayMenu()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();
        var settings = menu.Items.Add("Settings / 设置");
        settings.Click += (_, _) => Dispatcher.Invoke(() => _viewModel?.OpenSettingsCommand.Execute(null));
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        var exit = menu.Items.Add("Exit / 退出");
        exit.Click += (_, _) => Dispatcher.Invoke(() => Shutdown());
        menu.Show(System.Windows.Forms.Cursor.Position);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Remove tray
        if (_trayAdded)
        {
            var hwnd = new WindowInteropHelper(_mainWindow!).Handle;
            var nid = new NativeMethods.NOTIFYICONDATA
            { cbSize = Marshal.SizeOf<NativeMethods.NOTIFYICONDATA>(), hWnd = hwnd, uID = 1 };
            NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_DELETE, ref nid);
        }
        _bgService?.Dispose();
        _viewModel?.Dispose();
        base.OnExit(e);
    }

    private static IntPtr CreateAkatiIcon()
    {
        int size = 64;
        using var bmp = new System.Drawing.Bitmap(size, size);
        using var g = System.Drawing.Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        // Dark circular background
        g.Clear(System.Drawing.Color.FromArgb(0, 0x1A, 0x1A, 0x1A));
        using var bgBrush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(0x1A, 0x1A, 0x1A));
        g.FillEllipse(bgBrush, 2, 2, size - 4, size - 4);

        // 4 colored arc segments
        var colors = new[] {
            System.Drawing.Color.FromArgb(0x60, 0xA5, 0xFA),
            System.Drawing.Color.FromArgb(0x4A, 0xDE, 0x80),
            System.Drawing.Color.FromArgb(0xFA, 0xCC, 0x15),
            System.Drawing.Color.FromArgb(0xF4, 0x72, 0xB6),
        };

        float cx = size / 2f, cy = size / 2f;
        float outerR = size / 2f - 3;
        float innerR = size / 4f;

        for (int i = 0; i < 4; i++)
        {
            float startA = i * 90 - 90;
            using var pen = new System.Drawing.Pen(colors[i], 4f);
            pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
            pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
            float midR = (outerR + innerR) / 2;
            float sa = startA * MathF.PI / 180;
            float ea = (startA + 80) * MathF.PI / 180;
            float x1 = cx + midR * MathF.Cos(sa);
            float y1 = cy + midR * MathF.Sin(sa);
            float x2 = cx + midR * MathF.Cos(ea);
            float y2 = cy + midR * MathF.Sin(ea);
            g.DrawArc(pen, cx - midR, cy - midR, midR * 2, midR * 2, startA, 80);
        }

        // Center circle
        using var centerBrush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(30, 30, 30));
        g.FillEllipse(centerBrush, cx - innerR + 1, cy - innerR + 1, (innerR - 1) * 2, (innerR - 1) * 2);
        using var centerPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(120, 120, 120), 1f);
        g.DrawEllipse(centerPen, cx - innerR + 1, cy - innerR + 1, (innerR - 1) * 2, (innerR - 1) * 2);
        using var dotBrush = new System.Drawing.SolidBrush(System.Drawing.Color.White);
        g.FillEllipse(dotBrush, cx - 3, cy - 3, 6, 6);

        // Outer ring
        using var ringPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(60, 255, 255, 255), 0.5f);
        g.DrawEllipse(ringPen, 2, 2, size - 4, size - 4);

        return bmp.GetHicon();
    }

    [DllImport("user32.dll")] static extern IntPtr LoadIconW(IntPtr hInstance, IntPtr lpIconName);
}
