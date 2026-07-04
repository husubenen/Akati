using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using RadialWheel.Models;
using RadialWheel.Services;

namespace RadialWheel;

public class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly ConfigService _configService;
    private readonly ProcessLaunchService _launchService;
    private readonly IconExtractionService _iconService;
    private WheelConfig _config;

    private bool _isWheelVisible;
    private int _activeWheel;
    private string _activeWheelTitle = "";

    public MainViewModel(ConfigService configService, ProcessLaunchService launchService, IconExtractionService iconService)
    {
        _configService = configService;
        _launchService = launchService;
        _iconService = iconService;
        _config = _configService.Load();

        ShowWheelCommand = new RelayCommand(ShowWheel);
        HideWheelCommand = new RelayCommand(HideWheel);
        OpenSettingsCommand = new RelayCommand(OpenSettings);

        LoadCurrentWheel();
    }

    public ObservableCollection<WheelItemViewModel> Items { get; } = new();
    public int WheelCount => _config.WheelTitles.Count;

    public bool IsWheelVisible
    {
        get => _isWheelVisible;
        set { _isWheelVisible = value; OnPropertyChanged(); }
    }

    public int ActiveWheel
    {
        get => _activeWheel;
        set { if (value >= 0 && value < WheelCount) { _activeWheel = value; ActiveWheelTitle = _config.WheelTitles[value]; LoadCurrentWheel(); OnPropertyChanged(); } }
    }

    public string ActiveWheelTitle
    {
        get => _activeWheelTitle;
        set { _activeWheelTitle = value; OnPropertyChanged(); }
    }

    public ICommand ShowWheelCommand { get; }
    public ICommand HideWheelCommand { get; }
    public ICommand OpenSettingsCommand { get; }

    public void NextWheel()
    {
        if (WheelCount == 0) return;
        ActiveWheel = (_activeWheel + 1) % WheelCount;
    }

    public void PrevWheel()
    {
        if (WheelCount == 0) return;
        ActiveWheel = (_activeWheel - 1 + WheelCount) % WheelCount;
    }

    private void LoadCurrentWheel()
    {
        Items.Clear();
        var items = _config.Items
            .Where(i => i.Enabled && i.Group == _activeWheel)
            .OrderBy(i => i.Order)
            .ToList();

        foreach (var item in items)
        {
            var vm = new WheelItemViewModel(item, ExecuteItem);

            if (!string.IsNullOrEmpty(item.ExecutablePath))
            {
                if (item.ExecutablePath.StartsWith("builtin://", StringComparison.OrdinalIgnoreCase))
                {
                    vm.IconSource = GetBuiltinIcon(item.ExecutablePath);
                }
                else
                {
                    Task.Run(() =>
                    {
                        var icon = _iconService.GetIcon(item.ExecutablePath);
                        if (icon != null)
                            Application.Current?.Dispatcher.Invoke(() => vm.IconSource = icon);
                    });
                }
            }

            Items.Add(vm);
        }

        // Set colors from palette
        var palette = new[] {
            System.Windows.Media.Color.FromRgb(0x60,0xA5,0xFA), System.Windows.Media.Color.FromRgb(0x4A,0xDE,0x80),
            System.Windows.Media.Color.FromRgb(0xFA,0xCC,0x15), System.Windows.Media.Color.FromRgb(0xF4,0x72,0xB6),
            System.Windows.Media.Color.FromRgb(0xC0,0x84,0xFC), System.Windows.Media.Color.FromRgb(0x38,0xBD,0xF8),
            System.Windows.Media.Color.FromRgb(0xFB,0x92,0x3C), System.Windows.Media.Color.FromRgb(0x34,0xD3,0x99),
        };
        for (int i = 0; i < Items.Count; i++)
        {
            Items[i].Color = palette[i % palette.Length].ToString();
        }
    }

    public void ReloadConfig()
    {
        _config = _configService.Load();
        LoadCurrentWheel();
    }

    private void ExecuteItem(WheelItemViewModel item)
    {
        if (_launchService.Launch(item))
            HideWheel();
    }

    private void ShowWheel()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            LoadCurrentWheel();
            IsWheelVisible = true;
        });
    }

    private void HideWheel()
    {
        Application.Current.Dispatcher.Invoke(() => IsWheelVisible = false);
    }

    private void OpenSettings()
    {
        var settings = new Views.SettingsWindow();
        settings.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        settings.ShowDialog();
        if (settings.DialogResult == true)
            ReloadConfig();
    }

    // ── Builtin icons ───────────────────────────────────────────
    private static ImageSource? GetBuiltinIcon(string path)
    {
        var action = path.Replace("builtin://", "");
        var geo = action switch
        {
            "settings" => Geometry.Parse("M12,15.5A3.5,3.5 0 0,1 8.5,12A3.5,3.5 0 0,1 12,8.5A3.5,3.5 0 0,1 15.5,12A3.5,3.5 0 0,1 12,15.5M19.43,12.97C19.47,12.65 19.5,12.32 19.5,12C19.5,11.68 19.47,11.35 19.43,11.03L21.54,9.38C21.73,9.22 21.78,8.95 21.66,8.73L19.66,5.27C19.54,5.05 19.27,4.97 19.05,5.05L16.56,6.05C16.04,5.65 15.5,5.32 14.87,5.07L14.5,2.42C14.46,2.18 14.25,2 14,2H10C9.75,2 9.54,2.18 9.5,2.42L9.13,5.07C8.5,5.32 7.96,5.65 7.44,6.05L4.95,5.05C4.73,4.97 4.46,5.05 4.34,5.27L2.34,8.73C2.21,8.95 2.27,9.22 2.46,9.38L4.57,11.03C4.53,11.35 4.5,11.68 4.5,12C4.5,12.32 4.53,12.65 4.57,12.97L2.46,14.62C2.27,14.78 2.21,15.05 2.34,15.27L4.34,18.73C4.46,18.95 4.73,19.03 4.95,18.95L7.44,17.95C7.96,18.35 8.5,18.68 9.13,18.93L9.5,21.58C9.54,21.82 9.75,22 10,22H14C14.25,22 14.46,21.82 14.5,21.58L14.87,18.93C15.5,18.68 16.04,18.35 16.56,17.95L19.05,18.95C19.27,19.03 19.54,18.95 19.66,18.73L21.66,15.27C21.78,15.05 21.73,14.78 21.54,14.62L19.43,12.97Z"),
            "always-on-top" => Geometry.Parse("M7,14H5V19H19V14H17V17H7V14M5,10H19V12H5V10M19,8H5V5H19V8Z"),
            "color-picker" => Geometry.Parse("M17.5,12A1.5,1.5 0 0,1 16,10.5A1.5,1.5 0 0,1 17.5,9A1.5,1.5 0 0,1 19,10.5A1.5,1.5 0 0,1 17.5,12M14.5,8A1.5,1.5 0 0,1 13,6.5A1.5,1.5 0 0,1 14.5,5A1.5,1.5 0 0,1 16,6.5A1.5,1.5 0 0,1 14.5,8M9.5,8A1.5,1.5 0 0,1 8,6.5A1.5,1.5 0 0,1 9.5,5A1.5,1.5 0 0,1 11,6.5A1.5,1.5 0 0,1 9.5,8M4.91,7.82C3.7,9.33 4.16,11.23 5.59,12.27L12,18.34L18.41,12.27C19.84,11.23 20.3,9.33 19.09,7.82L12,1.5L4.91,7.82Z"),
            "sleep-timer" => Geometry.Parse("M12,20A7,7 0 0,1 5,13A7,7 0 0,1 12,6A7,7 0 0,1 19,13A7,7 0 0,1 12,20M12,4A9,9 0 0,0 3,13A9,9 0 0,0 12,22A9,9 0 0,0 21,13A9,9 0 0,0 12,4M12.5,8H11V14L15.25,16.75L16,15.34L12.5,13.25V8Z"),
            "boss-key" => Geometry.Parse("M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2M11,4.07V6.09C9.16,6.45 7.76,7.87 7.41,9.72L5.39,9.72C5.61,7.11 7.52,4.92 10,4.24V4.07M10,7.5C10,7.78 10,8.05 10.06,8.3L8.55,9.61C8.28,8.73 8.08,7.8 8,6.84L10,7.5M13,4.07V4.24C14.24,4.45 15.33,5 16.19,5.8L14.86,7.12C14.41,6.77 13.86,6.5 13.27,6.37L13,4.07M13,19.93V17.91C14.84,17.55 16.24,16.13 16.59,14.28L18.61,14.28C18.39,16.89 16.48,19.08 14,19.76V19.93M12,17A5,5 0 0,0 17,12A5,5 0 0,0 12,7A5,5 0 0,0 7,12A5,5 0 0,0 12,17Z"),
            "screenshot" => Geometry.Parse("M4,4H7L9,2H15L17,4H20A2,2 0 0,1 22,6V18A2,2 0 0,1 20,20H4A2,2 0 0,1 2,18V6A2,2 0 0,1 4,4M12,7A5,5 0 0,0 7,12A5,5 0 0,0 12,17A5,5 0 0,0 17,12A5,5 0 0,0 12,7M12,9A3,3 0 0,1 15,12A3,3 0 0,1 12,15A3,3 0 0,1 9,12A3,3 0 0,1 12,9Z"),
            "terminal" => Geometry.Parse("M20,19V7H4V19H20M20,3A2,2 0 0,1 22,5V19A2,2 0 0,1 20,21H4A2,2 0 0,1 2,19V5C2,3.89 2.9,3 4,3H20M13,17V15H18V17H13M9.58,13L5.57,9H8.4L11.41,12L8.4,15H5.57L9.58,13Z"),
            "timer" => Geometry.Parse("M12,20A7,7 0 0,1 5,13A7,7 0 0,1 12,6A7,7 0 0,1 19,13A7,7 0 0,1 12,20M12,4A9,9 0 0,0 3,13A9,9 0 0,0 12,22A9,9 0 0,0 21,13A9,9 0 0,0 12,4M12.5,8H11V14L15.25,16.75L16,15.34L12.5,13.25V8Z"),
            "clipboard-history" => Geometry.Parse("M19,3H14.82C14.4,1.84 13.3,1 12,1C10.7,1 9.6,1.84 9.18,3H5A2,2 0 0,0 3,5V19A2,2 0 0,0 5,21H19A2,2 0 0,0 21,19V5A2,2 0 0,0 19,3M12,3A1,1 0 0,1 13,4A1,1 0 0,1 12,5A1,1 0 0,1 11,4A1,1 0 0,1 12,3M7,7H17V5H19V19H5V5H7V7M8,11H16V13H8V11M8,15H13V17H8V15Z"),
            _ => Geometry.Parse("M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2M12,4A8,8 0 0,1 20,12A8,8 0 0,1 12,20A8,8 0 0,1 4,12A8,8 0 0,1 12,4M11,7V10H8L12,14L16,10H13V7H11Z")
        };
        return new DrawingImage(new GeometryDrawing
        {
            Geometry = geo,
            Brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE0, 0xE0, 0xE0)),
        });
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public void Dispose() => _iconService.Dispose();
}
