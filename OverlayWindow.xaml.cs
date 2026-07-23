using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using CrosshairStudio.Models;

namespace CrosshairStudio;

public partial class OverlayWindow : Window
{
    private CrosshairPreset? _preset;

    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int GWL_EXSTYLE = -20;

    [DllImport("user32.dll")]
    private static extern System.IntPtr GetWindowLong(System.IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern System.IntPtr SetWindowLong(System.IntPtr hWnd, int nIndex, System.IntPtr dwNewLong);

    public OverlayWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        OverlayCanvas.SizeChanged += (_, _) => RenderCrosshair();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, (System.IntPtr)((int)exStyle | WS_EX_TRANSPARENT));
        RenderCrosshair();
    }

    public void UpdateCrosshair(CrosshairPreset? preset)
    {
        _preset = preset;
        Dispatcher.Invoke(RenderCrosshair);
    }

    private void RenderCrosshair()
    {
        OverlayCanvas.Children.Clear();
        var p = _preset;
        if (p == null) return;

        double cx = OverlayCanvas.ActualWidth / 2;
        double cy = OverlayCanvas.ActualHeight / 2;
        if (cx <= 0 || cy <= 0) return;

        double s = 1.5;
        double rad = p.Rotation * System.Math.PI / 180;

        // Circle
        if (p.HasCircle && p.CircleRadius > 0)
        {
            DrawCircle(cx, cy, p.CircleRadius * s, p.CircleThickness * s, p.Color, p.Opacity, p.IsOutline, p.OutlineThickness * s);
        }

        // Lines
        if (!p.CircleOnly)
        {
            bool drawTop = !p.TStyle && p.TopLine;
            bool drawBottom = p.BottomLine;
            bool drawLeft = p.LeftLine;
            bool drawRight = p.RightLine;

            if (p.Thickness > 0 && p.Length > 0)
            {
                if (drawTop)   RotateDraw(cx, cy, 0, -p.Gap * s, 0, -(p.Gap + p.Length) * s, rad);
                if (drawBottom) RotateDraw(cx, cy, 0, p.Gap * s, 0, (p.Gap + p.Length) * s, rad);
                if (drawLeft)  RotateDraw(cx, cy, -p.Gap * s, 0, -(p.Gap + p.Length) * s, 0, rad);
                if (drawRight) RotateDraw(cx, cy, p.Gap * s, 0, (p.Gap + p.Length) * s, 0, rad);
            }

            if (p.HasDot && p.DotSize > 0)
            {
                OverlayCanvas.Children.Add(new Ellipse
                {
                    Width = p.DotSize * s * 2,
                    Height = p.DotSize * s * 2,
                    Fill = new SolidColorBrush(p.Color),
                    Opacity = p.Opacity,
                });
                var dot = OverlayCanvas.Children[^1] as Ellipse;
                if (dot != null) { Canvas.SetLeft(dot, cx - dot.Width / 2); Canvas.SetTop(dot, cy - dot.Height / 2); }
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
                Stroke = new SolidColorBrush(Colors.Black),
                StrokeThickness = thickness + outlineThickness * 2,
                Opacity = 0.9,
            };
            Canvas.SetLeft(outerRing, cx - outerRing.Width / 2);
            Canvas.SetTop(outerRing, cy - outerRing.Height / 2);
            OverlayCanvas.Children.Add(outerRing);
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
        OverlayCanvas.Children.Add(ring);
    }

    private void RotateDraw(double cx, double cy, double dx1, double dy1, double dx2, double dy2, double rad)
    {
        double cos = System.Math.Cos(rad);
        double sin = System.Math.Sin(rad);
        double x1 = cx + dx1 * cos - dy1 * sin;
        double y1 = cy + dx1 * sin + dy1 * cos;
        double x2 = cx + dx2 * cos - dy2 * sin;
        double y2 = cy + dx2 * sin + dy2 * cos;

        if (_preset!.IsOutline)
        {
            OverlayCanvas.Children.Add(new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = new SolidColorBrush(Colors.Black),
                StrokeThickness = _preset.Thickness * 1.5 + _preset.OutlineThickness * 2,
                Opacity = 0.9,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
        }

        OverlayCanvas.Children.Add(new Line
        {
            X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
            Stroke = new SolidColorBrush(_preset.Color),
            StrokeThickness = _preset.Thickness * 1.5,
            Opacity = _preset.Opacity,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        });
    }
}