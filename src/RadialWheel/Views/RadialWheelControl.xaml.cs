using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;

namespace RadialWheel.Views;

public partial class RadialWheelControl : UserControl
{
    public event Action? CenterClicked;
    public int HoveredIndex => _hovered;
    public WheelItemViewModel? HoveredItem => _hovered >= 0 && _hovered < _sectors.Count ? _sectors[_hovered].Item : null;

    static readonly Color[] Palette = {
        Color.FromRgb(0x60,0xA5,0xFA), Color.FromRgb(0x4A,0xDE,0x80),
        Color.FromRgb(0xFA,0xCC,0x15), Color.FromRgb(0xF4,0x72,0xB6),
        Color.FromRgb(0xC0,0x84,0xFC), Color.FromRgb(0x38,0xBD,0xF8),
        Color.FromRgb(0xFB,0x92,0x3C), Color.FromRgb(0x34,0xD3,0x99),
    };

    const double SIZE = 520, CX = 260, CY = 260;
    const double INNER_R = 65, OUTER_R = 200;
    const double ICON_R = 132, LABEL_R = 240;

    private MainViewModel? _vm;
    private readonly List<SectorVisual> _sectors = new();
    private int _hovered = -1;

    public RadialWheelControl()
    {
        InitializeComponent();
        Loaded += (_, _) => { if (DataContext is MainViewModel vm) Bind(vm); };
        DataContextChanged += (_, _) => { if (DataContext is MainViewModel vm) Bind(vm); };
    }

    void Bind(MainViewModel vm) { _vm = vm; vm.Items.CollectionChanged += (_, _) => DrawWheel(); DrawWheel(); StartOrbitAnimation(); }

    void StartOrbitAnimation()
    {
        OrbitCW.Children.Clear();
        OrbitCCW.Children.Clear();
        double or = OUTER_R + 45;

        // Orbit ring
        var ring = new Ellipse { Width = or * 2, Height = or * 2,
            Stroke = new SolidColorBrush(Color.FromArgb(25, 255, 255, 255)), StrokeThickness = 0.5 };
        Canvas.SetLeft(ring, 260 - or); Canvas.SetTop(ring, 260 - or);
        OrbitCW.Children.Add(ring);

        // 3 planet dots (blue, r=5), one with moon system
        for (int i = 0; i < 3; i++)
        {
            double angle = i * 120;
            double rad = angle * Math.PI / 180;
            double px = 260 + or * Math.Cos(rad);
            double py = 260 + or * Math.Sin(rad);

            if (i == 0)
            {
                var sys = new Canvas { Width = 40, Height = 40, IsHitTestVisible = false };
                Canvas.SetLeft(sys, px - 20); Canvas.SetTop(sys, py - 20);
                var planet = new Ellipse { Width = 10, Height = 10,
                    Fill = new SolidColorBrush(Color.FromArgb(80, 0x60, 0xCD, 0xFF)) };
                Canvas.SetLeft(planet, 15); Canvas.SetTop(planet, 15);
                sys.Children.Add(planet);
                double mr = 14;
                var moonOrbit = new Ellipse { Width = mr * 2, Height = mr * 2,
                    Stroke = new SolidColorBrush(Color.FromArgb(45, 0x60, 0xCD, 0xFF)),
                    StrokeThickness = 0.5, StrokeDashArray = new DoubleCollection { 2, 2 } };
                Canvas.SetLeft(moonOrbit, 20 - mr); Canvas.SetTop(moonOrbit, 20 - mr);
                sys.Children.Add(moonOrbit);
                var moonContainer = new Canvas { Width = 40, Height = 40 };
                Canvas.SetLeft(moonContainer, 0); Canvas.SetTop(moonContainer, 0);
                var moonRot = new RotateTransform(0, 20, 20);
                moonContainer.RenderTransform = moonRot;
                moonContainer.Children.Add(new Ellipse { Width = 4, Height = 4,
                    Fill = new SolidColorBrush(Color.FromArgb(100, 0x60, 0xCD, 0xFF)) });
                Canvas.SetLeft(moonContainer.Children[0], 20 - 2); Canvas.SetTop(moonContainer.Children[0], 20 - mr - 2);
                sys.Children.Add(moonContainer);
                OrbitCW.Children.Add(sys);
                var moonAnim2 = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(3))
                { RepeatBehavior = RepeatBehavior.Forever };
                moonRot.BeginAnimation(RotateTransform.AngleProperty, moonAnim2);
            }
            else
            {
                var planet = new Ellipse { Width = 10, Height = 10,
                    Fill = new SolidColorBrush(Color.FromArgb(40, 0x60, 0xCD, 0xFF)) };
                Canvas.SetLeft(planet, px - 5); Canvas.SetTop(planet, py - 5);
                OrbitCW.Children.Add(planet);
            }
        }

        // 12 scattered dots
        var rng = new Random(42);
        for (int i = 0; i < 12; i++)
        {
            double a = rng.NextDouble() * 360, rd = a * Math.PI / 180;
            var dot = new Ellipse { Width = 2, Height = 2,
                Fill = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)) };
            Canvas.SetLeft(dot, 260 + or * Math.Cos(rd) - 1);
            Canvas.SetTop(dot, 260 + or * Math.Sin(rd) - 1);
            OrbitCW.Children.Add(dot);
        }

        // 2 arc segments at radius 260, clockwise (on OrbitCW)
        for (int i = 0; i < 2; i++)
        {
            OrbitCW.Children.Add(CreateArcPath(260, i * 180 + 30, i * 180 + 110, 1.2,
                Color.FromArgb(25, 0x60, 0xCD, 0xFF)));
        }

        // 1 arc segment at radius 265, counter-clockwise (on OrbitCCW)
        OrbitCCW.Children.Add(CreateArcPath(265, 45, 165, 1.2,
            Color.FromArgb(30, 0xFA, 0xCC, 0x15)));
    }

    Path CreateArcPath(double r, double startDeg, double endDeg, double thickness, Color color)
    {
        double sr = startDeg * Math.PI / 180, er = endDeg * Math.PI / 180;
        double halfT = thickness / 2;
        var geo = new PathGeometry();
        var fig = new PathFigure
        {
            StartPoint = new System.Windows.Point(CX + (r - halfT) * Math.Cos(sr), CY + (r - halfT) * Math.Sin(sr)),
            IsClosed = true
        };
        fig.Segments.Add(new LineSegment(new System.Windows.Point(CX + (r + halfT) * Math.Cos(sr), CY + (r + halfT) * Math.Sin(sr)), true));
        fig.Segments.Add(new ArcSegment(new System.Windows.Point(CX + (r + halfT) * Math.Cos(er), CY + (r + halfT) * Math.Sin(er)),
            new System.Windows.Size(r + halfT, r + halfT), 0, false, SweepDirection.Clockwise, true));
        fig.Segments.Add(new LineSegment(new System.Windows.Point(CX + (r - halfT) * Math.Cos(er), CY + (r - halfT) * Math.Sin(er)), true));
        fig.Segments.Add(new ArcSegment(new System.Windows.Point(CX + (r - halfT) * Math.Cos(sr), CY + (r - halfT) * Math.Sin(sr)),
            new System.Windows.Size(r - halfT, r - halfT), 0, false, SweepDirection.Counterclockwise, true));
        geo.Figures.Add(fig);
        return new Path { Data = geo, Fill = new SolidColorBrush(color), IsHitTestVisible = false };
    }

    void DrawWheel()
    {
        WheelCanvas.Children.Clear();
        _sectors.Clear();
        if (_vm == null || _vm.Items.Count == 0) return;

        int n = _vm.Items.Count;
        double seg = 360.0 / n;
        double gap = 2.5;

        // Dashed outer ring
        DrawRing(OUTER_R + 28, "#35FFFFFF", 1.5, new DoubleCollection { 3, 5 });
        // Inner ring
        DrawRing(INNER_R - 18, "#1AFFFFFF", 0.6, null);

        for (int i = 0; i < n; i++)
        {
            var item = _vm.Items[i];
            int idx = i;
            var color = Palette[i % Palette.Length];
            double sa = -90 + i * seg + gap / 2;
            double ea = -90 + (i + 1) * seg - gap / 2;

            // Sector with ScaleTransform centered on wheel
            var sector = MakeSector(sa, ea, INNER_R, OUTER_R);
            sector.Fill = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));     // ~16% white
            sector.Stroke = new SolidColorBrush(Color.FromArgb(140, color.R, color.G, color.B));
            sector.StrokeThickness = 1.0;
            sector.Cursor = System.Windows.Input.Cursors.Hand;
            sector.RenderTransformOrigin = new System.Windows.Point(CX / SIZE, CY / SIZE);
            var scale = new ScaleTransform(1, 1);
            sector.RenderTransform = scale;

            WheelCanvas.Children.Add(sector);

            // Icon
            double ma = -90 + i * seg + seg / 2;
            double rad = ma * Math.PI / 180;
            double ix = CX + ICON_R * Math.Cos(rad) - 12;
            double iy = CY + ICON_R * Math.Sin(rad) - 12;
            var icon = new System.Windows.Controls.Image { Width = 20, Height = 20, Opacity = 0.85, IsHitTestVisible = false };
            icon.SetBinding(System.Windows.Controls.Image.SourceProperty, new System.Windows.Data.Binding("IconSource") { Source = item });
            Canvas.SetLeft(icon, ix); Canvas.SetTop(icon, iy);
            WheelCanvas.Children.Add(icon);

            // Label
            double lx = CX + LABEL_R * Math.Cos(rad);
            double ly = CY + LABEL_R * Math.Sin(rad);
            bool right = Math.Cos(rad) > 0;
            var label = new TextBlock
            {
                Text = item.Name, FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)),
                FontFamily = new FontFamily("Microsoft YaHei UI"), IsHitTestVisible = false
            };
            label.Measure(new System.Windows.Size(1000, 1000));
            Canvas.SetLeft(label, right ? lx : lx - label.DesiredSize.Width);
            Canvas.SetTop(label, ly - label.DesiredSize.Height / 2);
            WheelCanvas.Children.Add(label);

            var vis = new SectorVisual { Sector = sector, Scale = scale, Icon = icon, Label = label, Color = color, Item = item, Index = i };
            _sectors.Add(vis);

            sector.MouseLeftButtonDown += (_, _) => { item.ExecuteCommand.Execute(null); CenterClicked?.Invoke(); };
        }

        // Angle-based hover handled by MainWindow (full-screen mouse tracking)
    }

    public void CheckHover(System.Windows.Point screenPoint)
    {
        var pos = WheelCanvas.PointFromScreen(screenPoint);
        double dx = pos.X - CX, dy = pos.Y - CY;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        if (dist < INNER_R - 5) { ClearHover(); return; }
        double angle = Math.Atan2(dy, dx) * 180 / Math.PI;
        if (angle < 0) angle += 360;
        double adjusted = (angle + 90) % 360;
        int n = _vm?.Items.Count ?? 0;
        if (n == 0) return;
        SetHover((int)(adjusted / (360.0 / n)) % n);
    }

    public int GetSectorIndexAt(System.Windows.Point screenPoint)
    {
        var pos = WheelCanvas.PointFromScreen(screenPoint);
        double dx = pos.X - CX, dy = pos.Y - CY;
        double angle = Math.Atan2(dy, dx) * 180 / Math.PI;
        if (angle < 0) angle += 360;
        double adjusted = (angle + 90) % 360;
        int n = _vm?.Items.Count ?? 0;
        if (n == 0) return -1;
        return (int)(adjusted / (360.0 / n)) % n;
    }

    public System.Windows.Point GetWheelCenter() => WheelCanvas.PointToScreen(new System.Windows.Point(CX, CY));
    public double GetInnerRadius() => INNER_R;

    // ── Hover with spring animation ──────────────────────────────
    void SetHover(int idx)
    {
        if (idx == _hovered) return;
        ClearHoverQuick();
        _hovered = idx;
        var v = _sectors[idx];
        var c = v.Color;

        // Spring scale: 1.0 → 1.08
        AnimateTo(v.Scale, ScaleTransform.ScaleXProperty, 1.08, 0.22, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.4 });
        AnimateTo(v.Scale, ScaleTransform.ScaleYProperty, 1.08, 0.22, new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.4 });

        // Border brighten + thicker
        v.Sector.Fill = new SolidColorBrush(Color.FromArgb(55, 255, 255, 255));
        v.Sector.Stroke = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
        v.Sector.StrokeThickness = 1.8;

        // Label color
        v.Label.Foreground = new SolidColorBrush(c);

        // Icon
        v.Icon.Opacity = 1;
        v.Icon.Width = 24; v.Icon.Height = 24;
        double ma = -90 + v.Index * (360.0 / _vm!.Items.Count) + (360.0 / _vm.Items.Count) / 2;
        double rad = ma * Math.PI / 180;
        Canvas.SetLeft(v.Icon, CX + (ICON_R + 6) * Math.Cos(rad) - 12);
        Canvas.SetTop(v.Icon, CY + (ICON_R + 6) * Math.Sin(rad) - 12);

        // Center hub
        HubDefault.Visibility = Visibility.Collapsed;
        HubHovered.Visibility = Visibility.Visible;
        HubIcon.Source = v.Item.IconSource;
        HubLabel.Text = v.Item.Name;
        HubLabel.Foreground = new SolidColorBrush(c);
        HubBg.Fill = new SolidColorBrush(Color.FromArgb(30, c.R, c.G, c.B));
        HubBg.Stroke = new SolidColorBrush(Color.FromArgb(120, c.R, c.G, c.B));
    }

    void ClearHover() { ClearHoverQuick(); _hovered = -1; RestoreHub(); }

    void ClearHoverQuick()
    {
        if (_hovered < 0 || _hovered >= _sectors.Count) return;
        var v = _sectors[_hovered];
        var c = v.Color;

        // Spring back: scale → 1.0
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        AnimateTo(v.Scale, ScaleTransform.ScaleXProperty, 1.0, 0.25, ease);
        AnimateTo(v.Scale, ScaleTransform.ScaleYProperty, 1.0, 0.25, ease);

        // Restore
        v.Sector.Fill = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255));
        v.Sector.Stroke = new SolidColorBrush(Color.FromArgb(140, c.R, c.G, c.B));
        v.Sector.StrokeThickness = 1.0;

        // Restore label
        v.Label.Foreground = new SolidColorBrush(Color.FromArgb(120, 255, 255, 255));

        // Restore icon
        v.Icon.Opacity = 0.85;
        v.Icon.Width = 20; v.Icon.Height = 20;
        double ma = -90 + v.Index * (360.0 / _vm!.Items.Count) + (360.0 / _vm.Items.Count) / 2;
        double rad = ma * Math.PI / 180;
        Canvas.SetLeft(v.Icon, CX + ICON_R * Math.Cos(rad) - 10);
        Canvas.SetTop(v.Icon, CY + ICON_R * Math.Sin(rad) - 10);
    }

    void RestoreHub()
    {
        HubDefault.Visibility = Visibility.Visible;
        HubHovered.Visibility = Visibility.Collapsed;
        HubBg.Fill = new SolidColorBrush(Color.FromArgb(10, 255, 255, 255));
        HubBg.Stroke = new SolidColorBrush(Color.FromArgb(21, 255, 255, 255));
    }

    static void AnimateTo(ScaleTransform t, DependencyProperty prop, double to, double sec, IEasingFunction ease)
    {
        var a = new DoubleAnimation(to, TimeSpan.FromSeconds(sec)) { EasingFunction = ease };
        t.BeginAnimation(prop, a);
    }

    // ── Geometry ─────────────────────────────────────────────────
    static Path MakeSector(double sd, double ed, double iR, double oR)
    {
        double sr = sd * Math.PI / 180, er = ed * Math.PI / 180;
        var x1 = new System.Windows.Point(CX + iR * Math.Cos(sr), CY + iR * Math.Sin(sr));
        var x2 = new System.Windows.Point(CX + oR * Math.Cos(sr), CY + oR * Math.Sin(sr));
        var x3 = new System.Windows.Point(CX + oR * Math.Cos(er), CY + oR * Math.Sin(er));
        var x4 = new System.Windows.Point(CX + iR * Math.Cos(er), CY + iR * Math.Sin(er));
        var fig = new PathFigure { StartPoint = x1, IsClosed = true };
        fig.Segments.Add(new LineSegment(x2, true));
        fig.Segments.Add(new ArcSegment(x3, new System.Windows.Size(oR, oR), 0, ed - sd > 180, SweepDirection.Clockwise, true));
        fig.Segments.Add(new LineSegment(x4, true));
        fig.Segments.Add(new ArcSegment(x1, new System.Windows.Size(iR, iR), 0, ed - sd > 180, SweepDirection.Counterclockwise, true));
        return new Path { Data = new PathGeometry(new[] { fig }) };
    }

    void DrawRing(double r, string hex, double t, DoubleCollection? d)
    {
        var ring = new Ellipse { Width = r * 2, Height = r * 2, Stroke = (SolidColorBrush)new BrushConverter().ConvertFrom(hex)!, StrokeThickness = t, IsHitTestVisible = false };
        if (d != null) ring.StrokeDashArray = d;
        Canvas.SetLeft(ring, CX - r); Canvas.SetTop(ring, CY - r);
        WheelCanvas.Children.Add(ring);
    }

    // ── Entrance/exit ────────────────────────────────────────────
    public void AnimateEntrance()
    {
        ResumeOrbitAnimation();
        RenderTransform = new ScaleTransform(0.7, 0.7);
        RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        Opacity = 0;
        var t = (ScaleTransform)RenderTransform;
        var ease = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };
        t.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.7, 1.0, TimeSpan.FromMilliseconds(250)) { EasingFunction = ease });
        t.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.7, 1.0, TimeSpan.FromMilliseconds(250)) { EasingFunction = ease });
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
    }

    public void AnimateExit()
    {
        PauseOrbitAnimation();
        var t = (ScaleTransform)RenderTransform;
        var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
        t.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, 0.7, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
        t.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, 0.7, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
        BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(150)));
    }

    void PauseOrbitAnimation()
    {
        OrbitCWRot.BeginAnimation(RotateTransform.AngleProperty, null);
        OrbitCCWRot.BeginAnimation(RotateTransform.AngleProperty, null);
    }

    void ResumeOrbitAnimation()
    {
        var cw = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(20))
        { RepeatBehavior = RepeatBehavior.Forever };
        var ccw = new DoubleAnimation(0, -360, TimeSpan.FromSeconds(20))
        { RepeatBehavior = RepeatBehavior.Forever };
        OrbitCWRot.BeginAnimation(RotateTransform.AngleProperty, cw);
        OrbitCCWRot.BeginAnimation(RotateTransform.AngleProperty, ccw);
    }

    void CenterHub_Click(object sender, MouseButtonEventArgs e) => CenterClicked?.Invoke();

    class SectorVisual
    {
        public Path Sector = null!;
        public ScaleTransform Scale = null!;
        public System.Windows.Controls.Image Icon = null!;
        public TextBlock Label = null!;
        public Color Color;
        public WheelItemViewModel Item = null!;
        public int Index;
    }
}
