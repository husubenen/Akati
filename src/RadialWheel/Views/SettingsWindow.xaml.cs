using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using RadialWheel.Models;
using RadialWheel.Services;
using Button = System.Windows.Controls.Button;
using TextBox = System.Windows.Controls.TextBox;
using RadioButton = System.Windows.Controls.RadioButton;
using ListView = System.Windows.Controls.ListView;
using Color = System.Windows.Media.Color;

namespace RadialWheel.Views;

public partial class SettingsWindow : Window
{
    private readonly ConfigService _configService;
    private readonly List<WheelItem> _items;
    private readonly List<ProcessEntry> _excludedItems;
    private string[] _titles;
    private int _activeWheelIdx;

    private static readonly Dictionary<string, string> Builtins = new()
    {
        ["builtin://terminal"] = "Terminal / 终端",
        ["builtin://always-on-top"] = "Always on Top / 窗口置顶",
        ["builtin://color-picker"] = "Color Picker / 取色器",
        ["builtin://sleep-timer"] = "Sleep Timer / 定时休眠",
        ["builtin://boss-key"] = "Boss Key / 老板键",
        ["builtin://screenshot"] = "Screenshot / 截图",
        ["builtin://timer"] = "Quick Timer / 快速计时器",
        ["builtin://clipboard-history"] = "Clipboard History / 剪贴板历史",
    };

    public SettingsWindow()
    {
        InitializeComponent();
        _configService = new ConfigService();
        var config = _configService.Load();

        _titles = config.WheelTitles.Count >= 4
            ? config.WheelTitles.Take(4).ToArray()
            : new[] { "Main", "Work", "Play", "Tools" };

        _items = config.Items.Select(i => new WheelItem
        {
            Name = i.Name, ExecutablePath = i.ExecutablePath,
            Arguments = i.Arguments, Enabled = i.Enabled,
            Order = i.Order, Group = i.Group, Color = i.Color
        }).ToList();

        _excludedItems = config.ExcludedProcesses.Select(p => new ProcessEntry { Name = p, Title = "" }).ToList();

        // Build wheel tabs
        for (int i = 0; i < 4; i++)
        {
            var idx = i;
            var rb = new RadioButton
            {
                Content = _titles[i], Tag = i,
                GroupName = "Wheels",
                IsChecked = i == 0
            };
            rb.Click += (_, _) => SelectWheel(idx);
            rb.MouseDoubleClick += (_, _) => RenameWheel(idx, rb);
            WheelTabs.Children.Add(rb);
        }

        // Built-in list
        foreach (var kv in Builtins)
        {
            BuiltinListBox.Items.Add(new BuiltinEntry { Key = kv.Key, Name = kv.Value });
        }

        SelectWheel(0);
    }

    // ── Wheel tabs ──────────────────────────────────────────────
    private void SelectWheel(int idx)
    {
        _activeWheelIdx = idx;
        ShortcutListView.ItemsSource = _items.Where(i => i.Group == idx).OrderBy(i => i.Order).ToList();
    }

    private void RenameWheel(int idx, RadioButton rb)
    {
        var dlg = new Window
        {
            Title = "Rename Wheel", Width = 280, Height = 120,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this,
            ResizeMode = ResizeMode.NoResize,
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)),
        };
        var sp = new StackPanel { Margin = new Thickness(16) };
        var tb = new TextBox
        {
            Text = _titles[idx], Height = 26,
            Background = new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x25)),
            Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)),
        };
        var btn = new Button
        {
            Content = "OK", Height = 26, Margin = new Thickness(0, 8, 0, 0),
            Background = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)),
        };
        btn.Click += (_, _) =>
        {
            var name = tb.Text.Trim();
            if (!string.IsNullOrWhiteSpace(name))
            {
                _titles[idx] = name;
                rb.Content = name;
                dlg.Close();
            }
        };
        sp.Children.Add(tb); sp.Children.Add(btn);
        dlg.Content = sp; dlg.ShowDialog();
    }

    // ── Shortcuts ───────────────────────────────────────────────

    private static string? ResolveShortcut(string lnkPath)
    {
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null) return null;
            dynamic shell = Activator.CreateInstance(type)!;
            dynamic shortcut = shell.CreateShortcut(lnkPath);
            string target = shortcut.TargetPath;
            Marshal.ReleaseComObject(shortcut);
            Marshal.ReleaseComObject(shell);
            return !string.IsNullOrEmpty(target) && (System.IO.File.Exists(target) || System.IO.Directory.Exists(target)) ? target : null;
        }
        catch { return null; }
    }

    private void AddItem_Click(object sender, RoutedEventArgs e)
    {
        int count = _items.Count(i => i.Group == _activeWheelIdx);
        if (count >= 8) { StatusText.Text = "Max 8 items per wheel"; return; }
        PickFile(true);
    }

    private void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        int count = _items.Count(i => i.Group == _activeWheelIdx);
        if (count >= 8) { StatusText.Text = "Max 8 items per wheel"; return; }
        var dlg = new Window { Title = "Enter folder path", Width = 450, Height = 130, WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this, ResizeMode = ResizeMode.NoResize, Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)) };
        var sp = new StackPanel { Margin = new Thickness(16) };
        var tb = new TextBox { Height = 26, Text = "C:\\", Background = new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x25)), Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)) };
        var btn = new Button { Content = "Add", Height = 28, Margin = new Thickness(0, 8, 0, 0), Background = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)) };
        btn.Click += (_, _) => { var p = tb.Text.Trim(); if (Directory.Exists(p)) { AddResolved(p); dlg.Close(); } else StatusText.Text = "Folder not found"; };
        sp.Children.Add(new TextBlock { Text = "Paste or type folder path:", Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)), Margin = new Thickness(0, 0, 0, 8) });
        sp.Children.Add(tb); sp.Children.Add(btn); dlg.Content = sp; dlg.ShowDialog();
    }

    private void PickFile(bool requireFileExist)
    {
        using var dlg = new System.Windows.Forms.OpenFileDialog
        {
            Title = "Select file or shortcut",
            Filter = "All Supported|*.exe;*.lnk|All Files|*.*",
            CheckFileExists = true,
        };
        if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
        AddResolved(dlg.FileName);
    }

    private void AddResolved(string path)
    {
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            var target = ResolveShortcut(path);
            if (target != null)
            {
                path = target;
                // Use folder name if target is a directory, otherwise filename without extension
                name = Directory.Exists(target)
                    ? System.IO.Path.GetFileName(target)
                    : System.IO.Path.GetFileNameWithoutExtension(target);
            }
        }
        if (string.IsNullOrEmpty(name)) name = System.IO.Path.GetFileName(path);
        _items.Add(new WheelItem
        {
            Name = name, ExecutablePath = path, Enabled = true,
            Order = _items.Count(i => i.Group == _activeWheelIdx),
            Group = _activeWheelIdx
        });
        SelectWheel(_activeWheelIdx);
        StatusText.Text = "";
    }

    private void RemoveShortcut_Click(object sender, RoutedEventArgs e)
    {
        if (ShortcutListView.SelectedItem is WheelItem item)
        { _items.Remove(item); SelectWheel(_activeWheelIdx); }
    }

    private void MoveUp_Click(object sender, RoutedEventArgs e) => MoveItem(-1);
    private void MoveDown_Click(object sender, RoutedEventArgs e) => MoveItem(1);

    private void MoveItem(int delta)
    {
        var list = _items.Where(i => i.Group == _activeWheelIdx).OrderBy(i => i.Order).ToList();
        if (ShortcutListView.SelectedItem is not WheelItem sel) return;
        int li = list.IndexOf(sel);
        int target = li + delta;
        if (target < 0 || target >= list.Count) return;
        (list[li].Order, list[target].Order) = (list[target].Order, list[li].Order);
        SelectWheel(_activeWheelIdx);
    }

    // ── Built-in panel ──────────────────────────────────────────
    private void AddBuiltinsToWheel_Click(object sender, RoutedEventArgs e)
    {
        int existing = _items.Count(i => i.Group == _activeWheelIdx);
        foreach (BuiltinEntry entry in BuiltinListBox.SelectedItems)
        {
            if (existing >= 8) { StatusText.Text = "Max 8 items per wheel"; return; }
            // Skip if already in this wheel
            if (_items.Any(i => i.Group == _activeWheelIdx && i.ExecutablePath == entry.Key))
                continue;
            _items.Add(new WheelItem
            {
                Name = entry.Name, ExecutablePath = entry.Key,
                Enabled = true, Order = existing, Group = _activeWheelIdx
            });
            existing++;
        }
        SelectWheel(_activeWheelIdx);
        StatusText.Text = "";
    }

    // ── Excluded Apps dialog ────────────────────────────────────
    private void ShowExcludedDialog_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Window
        {
            Title = "Excluded Apps", Width = 600, Height = 400,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this,
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)),
        };
        var grid = new Grid { Margin = new Thickness(12) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition());
        var toolbar = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var lv = new ListView
        {
            Background = new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x25)),
            Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)),
        };
        var view = new GridView();
        view.Columns.Add(new GridViewColumn { Header = "Process", Width = 160, DisplayMemberBinding = new System.Windows.Data.Binding("Name") });
        view.Columns.Add(new GridViewColumn { Header = "Title", Width = 350, DisplayMemberBinding = new System.Windows.Data.Binding("Title") });
        lv.View = view;
        lv.ItemsSource = _excludedItems;

        var scanBtn = new Button { Content = "Scan Running Apps", Width = 120, Height = 26, Margin = new Thickness(0, 0, 8, 0), Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3A)), Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)) };
        scanBtn.Click += (_, _) => ScanProcesses(lv);
        var addBtn = new Button { Content = "Add Manual", Width = 90, Height = 26, Margin = new Thickness(0, 0, 8, 0), Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3A)), Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)) };
        addBtn.Click += (_, _) => AddManualExcluded(lv);
        var delBtn = new Button { Content = "Remove", Width = 70, Height = 26, Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x3A, 0x3A)), Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)), BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)) };
        delBtn.Click += (_, _) => { foreach (ProcessEntry pe in lv.SelectedItems.Cast<ProcessEntry>().ToList()) _excludedItems.Remove(pe); lv.Items.Refresh(); };

        toolbar.Children.Add(scanBtn); toolbar.Children.Add(addBtn); toolbar.Children.Add(delBtn);
        grid.Children.Add(toolbar);
        Grid.SetRow(toolbar, 0);
        grid.Children.Add(lv);
        Grid.SetRow(lv, 1);
        dlg.Content = grid;
        dlg.ShowDialog();
    }

    private void ScanProcesses(ListView lv)
    {
        var existing = _excludedItems.Select(x => x.Name.ToLower()).ToHashSet();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        _excludedItems.Clear();
        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                string n = proc.ProcessName, t = proc.MainWindowTitle;
                if (string.IsNullOrEmpty(t) || seen.Contains(n)) continue;
                seen.Add(n);
                _excludedItems.Add(new ProcessEntry { Name = n, Title = t, IsChecked = existing.Contains(n.ToLower()) });
            }
            catch { }
        }
        lv.Items.Refresh();
    }

    private void AddManualExcluded(ListView lv)
    {
        var dlg = new Window
        {
            Title = "Add Process", Width = 280, Height = 120,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this,
            ResizeMode = ResizeMode.NoResize,
            Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)),
        };
        var sp = new StackPanel { Margin = new Thickness(16) };
        var tb = new TextBox
        {
            Height = 26, Background = new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x25)),
            Foreground = new SolidColorBrush(Color.FromRgb(0xE0, 0xE0, 0xE0)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)),
        };
        var btn = new Button { Content = "Add", Height = 26, Margin = new Thickness(0, 8, 0, 0), Background = new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)) };
        btn.Click += (_, _) => { var n = tb.Text.Trim(); if (!string.IsNullOrWhiteSpace(n)) { _excludedItems.Add(new ProcessEntry { Name = n, Title = "(manual)" }); lv.Items.Refresh(); dlg.Close(); } };
        sp.Children.Add(tb); sp.Children.Add(btn);
        dlg.Content = sp; dlg.ShowDialog();
    }

    // ── Save ────────────────────────────────────────────────────
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        string status = "";
        for (int w = 0; w < 4; w++)
        {
            int count = _items.Count(i => i.Group == w);
            if (count > 8) { StatusText.Text = $"Wheel \"{_titles[w]}\" has {count} items (max 8). Remove some."; return; }
            if (count < 3)
            {
                // Auto-fill from builtins not already in this wheel
                var used = _items.Where(i => i.Group == w).Select(i => i.ExecutablePath).ToHashSet();
                var pool = Builtins.Where(kv => !used.Contains(kv.Key)).ToList();
                int order = count;
                while (count < 3 && pool.Count > 0)
                {
                    var pick = pool[Random.Shared.Next(pool.Count)];
                    _items.Add(new WheelItem { Name = pick.Value, ExecutablePath = pick.Key, Enabled = true, Order = order, Group = w });
                    pool.Remove(pick);
                    count++; order++;
                }
                status += $"Wheel \"{_titles[w]}\" auto-filled to {count} items. ";
            }
        }

        var config = new WheelConfig
        {
            WheelTitles = _titles.ToList(),
            Items = _items,
            ExcludedProcesses = _excludedItems.Select(x => x.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        };
        _configService.Save(config);
        StatusText.Text = status.Length > 0 ? status.Trim() : "Saved.";
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
}

public class BuiltinEntry { public string Key { get; set; } = ""; public string Name { get; set; } = ""; }
public class ProcessEntry { public string Name { get; set; } = ""; public string Title { get; set; } = ""; public bool IsChecked { get; set; } }
