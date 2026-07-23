using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace CrosshairStudio.Models;

public class ColorConverter : IValueConverter
{
    public static readonly ColorConverter Instance = new();

    public object Convert(object value, System.Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Color color)
            return new SolidColorBrush(color);
        return new SolidColorBrush(Colors.White);
    }

    public object ConvertBack(object value, System.Type targetType, object parameter, CultureInfo culture)
    {
        if (value is SolidColorBrush brush)
            return brush.Color;
        return Colors.White;
    }
}