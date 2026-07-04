using System.Diagnostics;

namespace RadialWheel.Services;

public sealed class ProcessLaunchService
{
    private static readonly Dictionary<string, Action> BuiltinActions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["builtin://settings"] = () => OpenSettings(),
        ["builtin://audio-switch"] = () => ToggleAudioDevice(),
        ["builtin://always-on-top"] = () => ToggleAlwaysOnTop(),
        ["builtin://color-picker"] = () => ActivateColorPicker(),
        ["builtin://sleep-timer"] = () => ShowSleepTimer(),
        ["builtin://screenshot-ocr"] = () => Screenshot(),
        ["builtin://screenshot"] = () => Screenshot(),
        ["builtin://boss-key"] = () => BossKey(),
        ["builtin://terminal"] = () => LaunchTerminal(),
        ["builtin://timer"] = () => ShowTimer(),
        ["builtin://clipboard-history"] = () => ShowClipboardHistory(),
    };

    public bool Launch(WheelItemViewModel item)
    {
        if (string.IsNullOrWhiteSpace(item.ExecutablePath))
            return false;

        if (item.ExecutablePath.StartsWith("builtin://", StringComparison.OrdinalIgnoreCase))
        {
            if (BuiltinActions.TryGetValue(item.ExecutablePath, out var action))
            {
                action();
                return true;
            }
            return false;
        }

        try
        {
            var path = item.ExecutablePath;
            bool isFolder = Directory.Exists(path);
            bool isLink = path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase);

            if (!isFolder && !File.Exists(path))
            {
                // Try as command name (e.g. "code", "claude") using ShellExecute
                try
                {
                    Process.Start(new ProcessStartInfo
                    { FileName = path, UseShellExecute = true });
                    return true;
                }
                catch
                {
                    MessageBox.Show(
                        $"Not found: {path}\n未找到：{path}",
                        "RadialWheel", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            // For folders: bring existing window to front
            if (isFolder && TryActivateExistingExplorer(path))
                return true;

            var psi = new ProcessStartInfo
            {
                FileName = isFolder ? "explorer.exe" : path,
                Arguments = isFolder ? $"\"{path}\"" : (item.Arguments ?? ""),
                UseShellExecute = isLink || isFolder,
                WorkingDirectory = isFolder ? "" : (Path.GetDirectoryName(path) ?? "")
            };

            Process.Start(psi);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Failed to launch: {item.Name}\n启动失败：{ex.Message}",
                "RadialWheel",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return false;
        }
    }

    private static void OpenSettings()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var settings = new Views.SettingsWindow();
            settings.Owner = Application.Current.MainWindow;
            settings.ShowDialog();
        });
    }

    private static void ToggleAudioDevice()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "ms-settings:sound",
            UseShellExecute = true
        });
    }

    private static void ToggleAlwaysOnTop()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return;

        // Exclude our own window
        var ownHwnd = new System.Windows.Interop.WindowInteropHelper(
            Application.Current.MainWindow).Handle;
        if (hwnd == ownHwnd) return;

        const int HWND_NOTOPMOST = -2;
        const int GWL_EXSTYLE = -20;
        const int WS_EX_TOPMOST = 0x00000008;

        int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
        if ((exStyle & WS_EX_TOPMOST) != 0)
        {
            NativeMethods.SetWindowPos(hwnd, new IntPtr(HWND_NOTOPMOST), 0, 0, 0, 0,
                NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOMOVE | NativeMethods.SWP_SHOWWINDOW);
        }
        else
        {
            NativeMethods.SetWindowPos(hwnd, new IntPtr(NativeMethods.HWND_TOPMOST), 0, 0, 0, 0,
                NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOMOVE | NativeMethods.SWP_SHOWWINDOW);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    private static void ActivateColorPicker()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var dialog = new System.Windows.Forms.ColorDialog();
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                var hex = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
                System.Windows.Clipboard.SetText(hex);
            }
        });
    }

    private static void ShowSleepTimer()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var result = MessageBox.Show(
                "Sleep in 30 min?  [ Yes ]\nCancel timer?  [ No ]\n\n30分钟后休眠？[ 是 ]\n取消定时？[ 否 ]",
                "Sleep Timer / 定时休眠",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "shutdown",
                    Arguments = "/s /t 1800",  // /s = sleep (not hibernate)
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
            else if (result == MessageBoxResult.No)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "shutdown",
                    Arguments = "/a",  // abort pending shutdown
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
        });
    }

    private static void BossKey()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            // 1. Hide wheel first (it's Topmost, so MinimizeAll won't affect it)
            var mainWindow = Application.Current.MainWindow;
            if (mainWindow != null) mainWindow.Visibility = System.Windows.Visibility.Hidden;

            // 2. Mute volume
            keybd_event(0xAD, 0, 0, UIntPtr.Zero);
            keybd_event(0xAD, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);

            // 3. Minimize all windows
            var shell = Type.GetTypeFromProgID("Shell.Application");
            if (shell != null)
            {
                dynamic? shellObj = Activator.CreateInstance(shell);
                shellObj?.MinimizeAll();
            }
        });
    }

    private static void Screenshot()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "ms-screenclip:",
            UseShellExecute = true
        });
    }

    private static bool TryActivateExistingExplorer(string folderPath)
    {
        try
        {
            string normalized = Path.GetFullPath(folderPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var shell = Type.GetTypeFromProgID("Shell.Application");
            if (shell == null) return false;
            dynamic sh = Activator.CreateInstance(shell)!;
            foreach (var win in sh.Windows())
            {
                try
                {
                    string? loc = win.LocationURL;
                    if (string.IsNullOrEmpty(loc)) continue;
                    // Explorer windows have file:/// URLs
                    if (loc.StartsWith("file:///", StringComparison.OrdinalIgnoreCase))
                    {
                        string decoded = Uri.UnescapeDataString(loc.Replace("file:///", "").Replace('/', '\\'));
                        string decodedNorm = Path.GetFullPath(decoded).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                        if (string.Equals(decodedNorm, normalized, StringComparison.OrdinalIgnoreCase))
                        {
                            // Bring to front
                            IntPtr hwnd = new IntPtr(win.HWND);
                            if (hwnd != IntPtr.Zero)
                            {
                                NativeMethods.SetForegroundWindow(hwnd);
                                NativeMethods.ShowWindow(hwnd, 9); // SW_RESTORE
                            }
                            return true;
                        }
                    }
                }
                catch { }
            }
        }
        catch { }
        return false;
    }

    // ── Quick Timer ─────────────────────────────────────────────
    private static void ShowTimer()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var dlg = new Window
            {
                Title = "Quick Timer", Width = 280, Height = 200,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Topmost = true,
                Background = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(0x1E, 0x1E, 0x1E)),
            };
            var sp = new System.Windows.Controls.StackPanel { Margin = new System.Windows.Thickness(20) };
            sp.Children.Add(new System.Windows.Controls.TextBlock
            { Text = "Countdown Timer / 倒计时", FontSize = 16, FontWeight = System.Windows.FontWeights.SemiBold,
              Foreground = new System.Windows.Media.SolidColorBrush(
                  System.Windows.Media.Color.FromRgb(0xE0, 0xE0, 0xE0)), Margin = new System.Windows.Thickness(0, 0, 0, 6) });
            sp.Children.Add(new System.Windows.Controls.TextBlock
            { Text = "Enter minutes:", FontSize = 12,
              Foreground = new System.Windows.Media.SolidColorBrush(
                  System.Windows.Media.Color.FromRgb(0x99, 0x99, 0x99)), Margin = new System.Windows.Thickness(0, 0, 0, 4) });

            var minutesBox = new System.Windows.Controls.TextBox
            { Text = "5", Height = 30, FontSize = 18, TextAlignment = System.Windows.TextAlignment.Center,
              Background = new System.Windows.Media.SolidColorBrush(
                  System.Windows.Media.Color.FromRgb(0x25, 0x25, 0x25)),
              Foreground = new System.Windows.Media.SolidColorBrush(
                  System.Windows.Media.Color.FromRgb(0xE0, 0xE0, 0xE0)),
              BorderBrush = new System.Windows.Media.SolidColorBrush(
                  System.Windows.Media.Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)),
            };
            sp.Children.Add(minutesBox);

            var startBtn = new System.Windows.Controls.Button
            { Content = "Start", Height = 32, Margin = new System.Windows.Thickness(0, 12, 0, 0),
              Background = new System.Windows.Media.SolidColorBrush(
                  System.Windows.Media.Color.FromRgb(0x00, 0x78, 0xD4)),
            };
            startBtn.Click += (_, _) =>
            {
                if (int.TryParse(minutesBox.Text, out int mins) && mins > 0)
                {
                    dlg.Close();
                    int ms = mins * 60000;
                    Task.Delay(ms).ContinueWith(_ =>
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                            MessageBox.Show($"Time's up! {mins} min passed.\n时间到！{mins} 分钟已过。",
                                "Timer", MessageBoxButton.OK, MessageBoxImage.Information));
                    });
                }
            };
            sp.Children.Add(startBtn);
            dlg.Content = sp;
            dlg.ShowDialog();
        });
    }

    // ── Clipboard History ───────────────────────────────────────
    private static void ShowClipboardHistory()
    {
        // Trigger Windows built-in clipboard history (Win+V)
        keybd_event(0x5B, 0, 0, UIntPtr.Zero); // VK_LWIN down
        keybd_event(0x56, 0, 0, UIntPtr.Zero); // V down
        keybd_event(0x56, 0, 2, UIntPtr.Zero);  // V up
        keybd_event(0x5B, 0, 2, UIntPtr.Zero);  // LWIN up
    }

    private static void LaunchTerminal()
    {
        try { Process.Start(new ProcessStartInfo { FileName = "wt.exe", UseShellExecute = true }); }
        catch { Process.Start(new ProcessStartInfo { FileName = "cmd.exe", UseShellExecute = true }); }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
}
