using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using CrosshairStudio.Models;
using CrosshairStudio.ViewModels;

namespace CrosshairStudio;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private CrosshairPreset? _subscribedPreset;
    private OverlayWindow? _overlay;

    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_ID = 9000;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(System.IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(System.IntPtr hWnd, int id);

    public MainWindow()
    {
        InitializeComponent();
        _vm = new MainViewModel();
        DataContext = _vm;
        _vm.PropertyChanged += OnViewModelPropertyChanged;
        SubscribeToPreset(_vm.SelectedPreset);
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        RenderPreview();
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var source = System.Windows.Interop.HwndSource.FromHwnd(hwnd);
        source?.AddHook(WndProc);
        RegisterHotKey(hwnd, HOTKEY_ID, 0, 0x71);
    }

    private System.IntPtr WndProc(System.IntPtr hwnd, int msg, System.IntPtr wParam, System.IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && (int)wParam == HOTKEY_ID)
        {
            _vm.ToggleOverlayCommand.Execute(null);
            handled = true;
        }
        return System.IntPtr.Zero;
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SelectedPreset))
        {
            SubscribeToPreset(_vm.SelectedPreset);
            RenderPreview();
            UpdateOverlay();
        }
        else if (e.PropertyName is nameof(MainViewModel.PreviewScale) or nameof(MainViewModel.PreviewBg))
            RenderPreview();
        else if (e.PropertyName == nameof(MainViewModel.IsOverlayVisible))
            ToggleOverlay();
    }

    private void SubscribeToPreset(CrosshairPreset? preset)
    {
        if (_subscribedPreset != null)
            _subscribedPreset.PropertyChanged -= OnPresetPropertyChanged;
        _subscribedPreset = preset;
        if (_subscribedPreset != null)
            _subscribedPreset.PropertyChanged += OnPresetPropertyChanged;
    }

    private void OnPresetPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        Dispatcher.Invoke(() => { RenderPreview(); UpdateOverlay(); });
    }

    private void OnPresetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_vm.SelectedPreset != _subscribedPreset)
        {
            SubscribeToPreset(_vm.SelectedPreset);
            RenderPreview();
            UpdateOverlay();
        }
    }

    private void ToggleOverlay()
    {
        if (_vm.IsOverlayVisible)
        {
            if (_overlay == null)
            {
                _overlay = new OverlayWindow();
                _overlay.Closed += (_, _) => _overlay = null;
            }
            _overlay.Show();
            UpdateOverlay();
        }
        else
        {
            _overlay?.Close();
            _overlay = null;
        }
    }

    private void UpdateOverlay() => _overlay?.UpdateCrosshair(_vm.SelectedPreset);

    private void RenderPreview()
    {
        PreviewCanvas.Children.Clear();
        var p = _vm.SelectedPreset;
        if (p == null) return;

        double cx = PreviewCanvas.ActualWidth / 2;
        double cy = PreviewCanvas.ActualHeight / 2;
        double s = _vm.PreviewScale;
        double rad = p.Rotation * System.Math.PI / 180;

        // Circle
        if (p.HasCircle && p.CircleRadius > 0)
        {
            DrawCircle(cx, cy, p.CircleRadius * s, p.CircleThickness * s, p.Color, p.Opacity, p.IsOutline, p.OutlineThickness * s);
        }

        // Lines (skip if CircleOnly)
        if (!p.CircleOnly)
        {
            bool drawTop = !p.TStyle && p.TopLine;
            bool drawBottom = p.BottomLine;
            bool drawLeft = p.LeftLine;
            bool drawRight = p.RightLine;

            if (p.Thickness > 0 && p.Length > 0)
            {
                double gap = p.Gap;
                double len = p.Length * s;
                double thick = p.Thickness * s;

                if (drawTop)
                    RotateDraw(cx, cy, 0, -gap * s, 0, -(gap + p.Length) * s, p, rad);
                if (drawBottom)
                    RotateDraw(cx, cy, 0, gap * s, 0, (gap + p.Length) * s, p, rad);
                if (drawLeft)
                    RotateDraw(cx, cy, -gap * s, 0, -(gap + p.Length) * s, 0, p, rad);
                if (drawRight)
                    RotateDraw(cx, cy, gap * s, 0, (gap + p.Length) * s, 0, p, rad);
            }

            // Dot
            if (p.HasDot && p.DotSize > 0)
            {
                var dot = new Ellipse
                {
                    Width = p.DotSize * s * 2,
                    Height = p.DotSize * s * 2,
                    Fill = new SolidColorBrush(p.Color),
                    Opacity = p.Opacity,
                };
                Canvas.SetLeft(dot, cx - dot.Width / 2);
                Canvas.SetTop(dot, cy - dot.Height / 2);
                PreviewCanvas.Children.Add(dot);
            }
        }
    }

    private void DrawCircle(double cx, double cy, double radius, double thickness, Color color, double opacity, bool outline, double outlineThickness)
    {
        if (outline)
        {
            var outerRing = new Ellipse
            {
                Width = (radius + outlineThickness) * 2,
                Height = (radius + outlineThickness) * 2,
                Stroke = new SolidColorBrush(Colors.White),
                StrokeThickness = thickness + outlineThickness * 2,
                Opacity = opacity,
            };
            Canvas.SetLeft(outerRing, cx - outerRing.Width / 2);
            Canvas.SetTop(outerRing, cy - outerRing.Height / 2);
            PreviewCanvas.Children.Add(outerRing);
        }

        var ring = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Stroke = new SolidColorBrush(color),
            StrokeThickness = thickness,
            Opacity = opacity,
        };
        Canvas.SetLeft(ring, cx - ring.Width / 2);
        Canvas.SetTop(ring, cy - ring.Height / 2);
        PreviewCanvas.Children.Add(ring);
    }

    private void RotateDraw(double cx, double cy, double dx1, double dy1, double dx2, double dy2, CrosshairPreset p, double rad)
    {
        double cos = System.Math.Cos(rad);
        double sin = System.Math.Sin(rad);
        double x1 = cx + dx1 * cos - dy1 * sin;
        double y1 = cy + dx1 * sin + dy1 * cos;
        double x2 = cx + dx2 * cos - dy2 * sin;
        double y2 = cy + dx2 * sin + dy2 * cos;

        if (p.IsOutline)
        {
            PreviewCanvas.Children.Add(new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = new SolidColorBrush(Colors.White),
                StrokeThickness = p.Thickness * _vm.PreviewScale + p.OutlineThickness * 2,
                Opacity = p.Opacity,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
        }

        PreviewCanvas.Children.Add(new Line
        {
            X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
            Stroke = new SolidColorBrush(p.Color),
            StrokeThickness = p.Thickness * _vm.PreviewScale,
            Opacity = p.Opacity,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        });
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnMaximizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnColorClick(object sender, RoutedEventArgs e)
    {
        if (_vm.SelectedPreset == null) return;
        var btn = (Button)sender;
        _vm.SelectedPreset.Color = (Color)System.Windows.Media.ColorConverter.ConvertFromString(btn.Tag.ToString()!);
    }

    private void OnCustomColor(object sender, RoutedEventArgs e)
    {
        if (_vm.SelectedPreset == null) return;
        var picker = new Models.CustomColorPicker();
        if (picker.ShowDialog(this))
            _vm.SelectedPreset.Color = picker.SelectedColor;
    }

    private void OnPreviewSizeChanged(object sender, SizeChangedEventArgs e) => RenderPreview();
    private void OnBgDark(object sender, RoutedEventArgs e) { _vm.PreviewBg = "dark"; RenderPreview(); }
    private void OnBgLight(object sender, RoutedEventArgs e) { _vm.PreviewBg = "light"; RenderPreview(); }
    private void OnBgGrid(object sender, RoutedEventArgs e) { _vm.PreviewBg = "grid"; RenderPreview(); }

    protected override void OnClosed(EventArgs e)
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        UnregisterHotKey(hwnd, HOTKEY_ID);
        _overlay?.Close();
        base.OnClosed(e);
    }
}