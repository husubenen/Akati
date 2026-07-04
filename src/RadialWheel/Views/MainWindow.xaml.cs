using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Color = System.Windows.Media.Color;
using Ellipse = System.Windows.Shapes.Ellipse;
using Point = System.Windows.Point;
using Size = System.Windows.Size;
using Path = System.Windows.Shapes.Path;

namespace RadialWheel.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _initialized;
    private bool _switching;
    private bool _cancelLaunch;
    private bool _mouseMoved;
    private Point _initialMousePos;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        SourceInitialized += OnSourceInitialized;
        Deactivated += OnDeactivated;
        KeyDown += OnKeyDown;
        MouseLeftButtonDown += OnOverlayClick;
        MouseWheel += OnMouseWheel;

        Wheel.CenterClicked += () => _viewModel.HideWheelCommand.Execute(null);
        MouseMove += (_, _) =>
        {
            if (_viewModel.IsWheelVisible && Wheel.Visibility == Visibility.Visible)
            {
                var cur = new Point(System.Windows.Forms.Cursor.Position.X, System.Windows.Forms.Cursor.Position.Y);
                double dx = cur.X - _initialMousePos.X, dy = cur.Y - _initialMousePos.Y;
                if (dx * dx + dy * dy > 36)
                {
                    _mouseMoved = true;
                    Wheel.CheckHover(cur);
                }
            }
        };

        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.IsWheelVisible))
            {
                if (_viewModel.IsWheelVisible) AnimateIn();
                else AnimateOut();
            }
        };
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int darkMode = 1;
        NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, Marshal.SizeOf(typeof(int)));
        int corners = 2;
        NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref corners, Marshal.SizeOf(typeof(int)));
        _initialized = true;
    }

    public void ShowWheel()
    {
        if (!_initialized) return;
        NativeMethods.GetCursorPos(out var pt);
        var hMon = NativeMethods.MonitorFromPoint(pt, 0);
        var mi = new NativeMethods.MONITORINFO { Size = Marshal.SizeOf<NativeMethods.MONITORINFO>() };
        NativeMethods.GetMonitorInfo(hMon, ref mi);
        Left = mi.Monitor.Left; Top = mi.Monitor.Top;
        Width = mi.Monitor.Right - mi.Monitor.Left;
        Height = mi.Monitor.Bottom - mi.Monitor.Top;
        Visibility = Visibility.Visible;
        Activate();
        UpdateDots();
    }

    // ── Scroll wheel switching ──────────────────────────────────
    private void OnMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if (!_viewModel.IsWheelVisible || _switching) return;

        _switching = true;
        var oldWheel = _viewModel.ActiveWheel;

        if (e.Delta > 0) _viewModel.PrevWheel();
        else _viewModel.NextWheel();

        if (oldWheel != _viewModel.ActiveWheel)
        {
            UpdateDots();
            WheelTitle.Text = _viewModel.ActiveWheelTitle;
            SwitchAnimation();
        }

        _switching = false;
        e.Handled = true;
    }

    private void SwitchAnimation()
    {
        var t = (ScaleTransform)Wheel.RenderTransform;

        // Main wheel: shrink + fade out
        var shrinkX = new DoubleAnimation(1.0, 0.5, TimeSpan.FromMilliseconds(130))
        { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
        var shrinkY = new DoubleAnimation(1.0, 0.5, TimeSpan.FromMilliseconds(130))
        { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(100));

        shrinkX.Completed += (_, _) =>
        {
            UpdateSubWheel();
            Wheel.AnimateEntrance();
            Activate();
        };

        t.BeginAnimation(ScaleTransform.ScaleXProperty, shrinkX);
        t.BeginAnimation(ScaleTransform.ScaleYProperty, shrinkY);
        Wheel.BeginAnimation(OpacityProperty, fadeOut);
        // NOTE: IndicatorCanvas is NOT animated here — it stays visible independently
    }

    private static readonly Color[] PillColors = {
        Color.FromRgb(0x60, 0xA5, 0xFA), Color.FromRgb(0x4A, 0xDE, 0x80),
        Color.FromRgb(0xFA, 0xCC, 0x15), Color.FromRgb(0xF4, 0x72, 0xB6),
    };
    private Border? _activePill;
    private Color _currentPillColor;
    private double _currentPillAngle;

    private void UpdateSubWheel()
    {
        int total = _viewModel.WheelCount;
        if (total <= 1) { IndicatorCanvas.Visibility = Visibility.Collapsed; return; }

        int wheel = _viewModel.ActiveWheel;
        var color = PillColors[wheel % PillColors.Length];
        double cx = 260, cy = 260, pillR = 252;
        double rangeMin = -30, rangeMax = 30, rangeSize = rangeMax - rangeMin;
        double targetAngle = rangeMin + rangeSize * (wheel + 0.5) / total;
        double rad = targetAngle * Math.PI / 180;
        double tx = cx + pillR * Math.Cos(rad);
        double ty = cy + pillR * Math.Sin(rad);
        double w = 40, h = 13;

        if (_activePill == null)
        {
            // First draw: create pill
            _activePill = new Border
            {
                Width = w, Height = h,
                CornerRadius = new CornerRadius(5),
                BorderBrush = new SolidColorBrush(Color.FromArgb(120, 0xFF, 0xFF, 0xFF)),
                BorderThickness = new Thickness(0.5),
            };
            _activePill.Effect = new System.Windows.Media.Effects.DropShadowEffect
            { BlurRadius = 8, ShadowDepth = 0, Opacity = 0.8 };
            var rot = new RotateTransform(0, w / 2, h / 2);
            _activePill.RenderTransform = rot;
            Canvas.SetLeft(_activePill, tx - w / 2);
            Canvas.SetTop(_activePill, ty - h / 2);
            IndicatorCanvas.Children.Add(_activePill);
            IndicatorCanvas.Visibility = Visibility.Visible;
            _currentPillAngle = targetAngle;
            _currentPillColor = color;
            _activePill.Background = new SolidColorBrush(color);
            ((System.Windows.Media.Effects.DropShadowEffect)_activePill.Effect).Color = color;
            UpdateRotation(rot, targetAngle, w, h);
        }
        else
        {
            // Fluid transition: animate position + color + rotation
            AnimatePillPosition(tx - w / 2, ty - h / 2);
            var rot = (RotateTransform)_activePill.RenderTransform;
            UpdateRotation(rot, targetAngle, w, h);

            // Color crossfade
            var fromColor = _currentPillColor;
            var colorAnim = new ColorAnimation(fromColor, color, TimeSpan.FromMilliseconds(400))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var brush = new SolidColorBrush(fromColor);
            _activePill.Background = brush;
            brush.BeginAnimation(SolidColorBrush.ColorProperty, colorAnim);
            ((System.Windows.Media.Effects.DropShadowEffect)_activePill.Effect).Color = color;
            _currentPillColor = color;
            _currentPillAngle = targetAngle;

            // Oil-like width pulse: stretch slightly then settle
            var widthAnim = new DoubleAnimationUsingKeyFrames();
            widthAnim.KeyFrames.Add(new EasingDoubleKeyFrame(w, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            widthAnim.KeyFrames.Add(new EasingDoubleKeyFrame(w * 1.6, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(150)))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            widthAnim.KeyFrames.Add(new EasingDoubleKeyFrame(w, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(400)))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            _activePill.BeginAnimation(WidthProperty, widthAnim);
        }
    }

    private void AnimatePillPosition(double toX, double toY)
    {
        var fromX = Canvas.GetLeft(_activePill);
        var fromY = Canvas.GetTop(_activePill);
        var fluidEase = new PowerEase { EasingMode = EasingMode.EaseOut, Power = 4 };

        var xAnim = new DoubleAnimation(fromX, toX, TimeSpan.FromMilliseconds(400)) { EasingFunction = fluidEase };
        var yAnim = new DoubleAnimation(fromY, toY, TimeSpan.FromMilliseconds(400)) { EasingFunction = fluidEase };
        _activePill!.BeginAnimation(Canvas.LeftProperty, xAnim);
        _activePill.BeginAnimation(Canvas.TopProperty, yAnim);
    }

    public void HandleRelease()
    {
        if (_cancelLaunch) { _cancelLaunch = false; return; }
        if (!_mouseMoved) return; // no launch if mouse didn't move
        var mousePos = new Point(System.Windows.Forms.Cursor.Position.X, System.Windows.Forms.Cursor.Position.Y);
        var center = Wheel.GetWheelCenter();
        double dx = mousePos.X - center.X, dy = mousePos.Y - center.Y;

        // Inside center hub → just dismiss
        if (Math.Sqrt(dx * dx + dy * dy) < Wheel.GetInnerRadius()) return;

        // Find sector by angle and launch
        int idx = Wheel.GetSectorIndexAt(mousePos);
        if (idx >= 0 && idx < _viewModel.Items.Count)
        {
            _viewModel.Items[idx].ExecuteCommand.Execute(null);
        }
    }

    private static void UpdateRotation(RotateTransform rot, double angle, double w, double h)
    {
        var fluidEase = new CubicEase { EasingMode = EasingMode.EaseOut };
        var rotAnim = new DoubleAnimation(rot.Angle, angle + 90, TimeSpan.FromMilliseconds(400)) { EasingFunction = fluidEase };
        rot.CenterX = w / 2; rot.CenterY = h / 2;
        rot.BeginAnimation(RotateTransform.AngleProperty, rotAnim);
    }

    private void UpdateDots()
    {
        Dots.Children.Clear();
        for (int i = 0; i < _viewModel.WheelCount; i++)
        {
            var dot = new Ellipse
            {
                Width = i == _viewModel.ActiveWheel ? 7 : 5,
                Height = i == _viewModel.ActiveWheel ? 7 : 5,
                Fill = i == _viewModel.ActiveWheel
                    ? new SolidColorBrush(Color.FromRgb(0x60, 0xCD, 0xFF))
                    : new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                Margin = new Thickness(4, 0, 4, 0)
            };
            Dots.Children.Add(dot);
        }
    }

    // ── Entrance / Exit ─────────────────────────────────────────
    private void AnimateIn()
    {
        ShowWheel();
        _initialMousePos = new Point(System.Windows.Forms.Cursor.Position.X, System.Windows.Forms.Cursor.Position.Y);
        _mouseMoved = false;
        _cancelLaunch = false;
        Wheel.Visibility = Visibility.Visible;
        UpdateSubWheel();
        Wheel.AnimateEntrance();
        WheelTitle.Text = _viewModel.ActiveWheelTitle;
        WheelTitle.Opacity = 1;
        OverlayBg.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300)));
        Hint.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 0.5, TimeSpan.FromMilliseconds(600)));
    }

    private void AnimateOut()
    {
        Wheel.AnimateExit();
        IndicatorCanvas.Visibility = Visibility.Collapsed;
        IndicatorCanvas.Children.Clear();
        _activePill = null;
        OverlayBg.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200)));
        Hint.BeginAnimation(OpacityProperty, new DoubleAnimation(0.5, 0, TimeSpan.FromMilliseconds(100)));
        var hide = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200));
        hide.Completed += (_, _) =>
        {
            if (!_viewModel.IsWheelVisible)
            {
                Wheel.Visibility = Visibility.Collapsed;
                Visibility = Visibility.Hidden;
            }
        };
        Wheel.BeginAnimation(OpacityProperty, hide);
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_viewModel.IsWheelVisible) _viewModel.HideWheelCommand.Execute(null);
    }

    private void OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (!_viewModel.IsWheelVisible) return;

        // ESC: close without launching
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            _cancelLaunch = true;
            _viewModel.HideWheelCommand.Execute(null);
            return;
        }

        // 1-4: jump to wheel
        if (e.Key >= System.Windows.Input.Key.D1 && e.Key <= System.Windows.Input.Key.D4)
        {
            int target = e.Key - System.Windows.Input.Key.D1;
            if (target != _viewModel.ActiveWheel && target < _viewModel.WheelCount)
            {
                _viewModel.ActiveWheel = target;
                UpdateSubWheel();
                UpdateDots();
                WheelTitle.Text = _viewModel.ActiveWheelTitle;
                Wheel.AnimateEntrance();
                Activate(); // keep keyboard focus
            }
            e.Handled = true;
        }
    }

    private void OnOverlayClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_viewModel.IsWheelVisible)
        {
            var pos = e.GetPosition(Wheel);
            if (pos.X < -20 || pos.Y < -20 || pos.X > Wheel.ActualWidth + 20 || pos.Y > Wheel.ActualHeight + 20)
                _viewModel.HideWheelCommand.Execute(null);
        }
    }
}
