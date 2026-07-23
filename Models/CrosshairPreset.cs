using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace CrosshairStudio.Models;

public class CrosshairPreset : INotifyPropertyChanged
{
    private string _name = "Новый пресет";
    private double _thickness = 2;
    private double _length = 10;
    private double _gap = 3;
    private double _dotSize;
    private bool _hasDot;
    private Color _color = Colors.Lime;
    private double _opacity = 1;
    private bool _isOutline;
    private double _outlineThickness = 1;
    private double _rotation;
    private string _previewBg = "dark";

    // Circle settings
    private bool _hasCircle;
    private double _circleRadius = 12;
    private double _circleThickness = 2;
    private bool _circleOnly;

    // Advanced line style
    private bool _tStyle;
    private bool _topLine = true;
    private bool _bottomLine = true;
    private bool _leftLine = true;
    private bool _rightLine = true;

    [JsonIgnore]
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    public string Name
    {
        get => _name;
        set { _name = value; OnPropertyChanged(); }
    }

    public double Thickness
    {
        get => _thickness;
        set { _thickness = Math.Max(0, value); OnPropertyChanged(); }
    }

    public double Length
    {
        get => _length;
        set { _length = Math.Max(0, value); OnPropertyChanged(); }
    }

    public double Gap
    {
        get => _gap;
        set { _gap = Math.Max(0, value); OnPropertyChanged(); }
    }

    public double DotSize
    {
        get => _dotSize;
        set { _dotSize = Math.Max(0, value); OnPropertyChanged(); HasDot = value > 0; }
    }

    [JsonIgnore]
    public bool HasDot
    {
        get => _hasDot;
        set { _hasDot = value; OnPropertyChanged(); }
    }

    [JsonConverter(typeof(ColorJsonConverter))]
    public Color Color
    {
        get => _color;
        set { _color = value; OnPropertyChanged(); }
    }

    public double Opacity
    {
        get => _opacity;
        set { _opacity = Math.Clamp(value, 0.05, 1); OnPropertyChanged(); }
    }

    public bool IsOutline
    {
        get => _isOutline;
        set { _isOutline = value; OnPropertyChanged(); }
    }

    public double OutlineThickness
    {
        get => _outlineThickness;
        set { _outlineThickness = Math.Max(0, value); OnPropertyChanged(); }
    }

    public double Rotation
    {
        get => _rotation;
        set { _rotation = value % 360; OnPropertyChanged(); }
    }

    [JsonIgnore]
    public string PreviewBg
    {
        get => _previewBg;
        set { _previewBg = value; OnPropertyChanged(); }
    }

    // Circle
    public bool HasCircle
    {
        get => _hasCircle;
        set { _hasCircle = value; OnPropertyChanged(); }
    }

    public double CircleRadius
    {
        get => _circleRadius;
        set { _circleRadius = Math.Max(2, value); OnPropertyChanged(); }
    }

    public double CircleThickness
    {
        get => _circleThickness;
        set { _circleThickness = Math.Max(0.5, value); OnPropertyChanged(); }
    }

    public bool CircleOnly
    {
        get => _circleOnly;
        set { _circleOnly = value; OnPropertyChanged(); }
    }

    public bool TStyle
    {
        get => _tStyle;
        set { _tStyle = value; OnPropertyChanged(); }
    }

    public bool TopLine
    {
        get => _topLine;
        set { _topLine = value; OnPropertyChanged(); }
    }

    public bool BottomLine
    {
        get => _bottomLine;
        set { _bottomLine = value; OnPropertyChanged(); }
    }

    public bool LeftLine
    {
        get => _leftLine;
        set { _leftLine = value; OnPropertyChanged(); }
    }

    public bool RightLine
    {
        get => _rightLine;
        set { _rightLine = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public CrosshairPreset Clone()
    {
        return new CrosshairPreset
        {
            Name = Name + " (копия)",
            Thickness = Thickness, Length = Length, Gap = Gap,
            DotSize = DotSize, HasDot = HasDot, Color = Color,
            Opacity = Opacity, IsOutline = IsOutline,
            OutlineThickness = OutlineThickness, Rotation = Rotation,
            PreviewBg = PreviewBg,
            HasCircle = HasCircle, CircleRadius = CircleRadius,
            CircleThickness = CircleThickness, CircleOnly = CircleOnly,
            TStyle = TStyle,
            TopLine = TopLine, BottomLine = BottomLine,
            LeftLine = LeftLine, RightLine = RightLine
        };
    }

    public string ToJson() => JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
    public static CrosshairPreset? FromJson(string json) => JsonSerializer.Deserialize<CrosshairPreset>(json);

    public static List<CrosshairPreset> GetDefaults()
    {
        return new()
        {
            new CrosshairPreset { Name = "Classic Cross", Thickness = 2, Length = 8, Gap = 4, Color = Colors.Lime },
            new CrosshairPreset { Name = "Precision Dot", Thickness = 0, Length = 0, Gap = 0, DotSize = 4, HasDot = true, Color = Colors.Cyan },
            new CrosshairPreset { Name = "Tactical", Thickness = 3, Length = 12, Gap = 2, Color = Colors.OrangeRed, IsOutline = true },
            new CrosshairPreset { Name = "Minimal", Thickness = 1, Length = 6, Gap = 5, Color = Colors.White, Opacity = 0.8 },
            new CrosshairPreset { Name = "Circle Dot", Thickness = 2, Length = 6, Gap = 3, DotSize = 2, HasDot = true, Color = Colors.Cyan, HasCircle = true, CircleRadius = 10, CircleThickness = 2 },
            new CrosshairPreset { Name = "Circle Only", Thickness = 0, Length = 0, Gap = 0, DotSize = 3, HasDot = true, Color = Colors.Gold, HasCircle = true, CircleOnly = true, CircleRadius = 14, CircleThickness = 2 },
            new CrosshairPreset { Name = "T-Style", Thickness = 2, Length = 8, Gap = 3, Color = Colors.HotPink, TStyle = true, TopLine = false, BottomLine = true, LeftLine = true, RightLine = true },
            new CrosshairPreset { Name = "Sniper", Thickness = 1, Length = 20, Gap = 1, Color = Colors.Red, IsOutline = true },
        };
    }
}

public class ColorJsonConverter : JsonConverter<Color>
{
    public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var hex = reader.GetString();
        if (hex == null) return Colors.White;
        return (Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
    }

    public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options)
        => writer.WriteStringValue($"#{value.R:X2}{value.G:X2}{value.B:X2}");
}