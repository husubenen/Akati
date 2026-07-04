using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Media;

namespace RadialWheel;

public class WheelItemViewModel : INotifyPropertyChanged
{
    private string _name = "";
    private string _executablePath = "";
    private string? _arguments;
    private bool _enabled = true;
    private int _order;
    private ImageSource? _iconSource;
    private string _color = "#60A5FA";

    public WheelItemViewModel(Models.WheelItem item, Action<WheelItemViewModel> executeCallback)
    {
        _name = item.Name;
        _executablePath = item.ExecutablePath;
        _arguments = item.Arguments;
        _enabled = item.Enabled;
        _order = item.Order;
        _color = item.Color;
        ExecuteCommand = new RelayCommand(() => executeCallback(this));
    }

    public string Name { get => _name; set { _name = value; OnPropertyChanged(); } }
    public string ExecutablePath { get => _executablePath; set { _executablePath = value; OnPropertyChanged(); } }
    public string? Arguments { get => _arguments; set { _arguments = value; OnPropertyChanged(); } }
    public bool Enabled { get => _enabled; set { _enabled = value; OnPropertyChanged(); } }
    public int Order { get => _order; set { _order = value; OnPropertyChanged(); } }
    public ImageSource? IconSource { get => _iconSource; set { _iconSource = value; OnPropertyChanged(); } }
    public string Color { get => _color; set { _color = value; OnPropertyChanged(); } }

    public ICommand ExecuteCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
