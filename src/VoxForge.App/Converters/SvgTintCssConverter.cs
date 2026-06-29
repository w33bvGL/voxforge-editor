using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace VoxForge.App.Converters;

public sealed class SvgTintCssConverter : IMultiValueConverter
{
    public static readonly SvgTintCssConverter Instance = new();

    private const double ViewBox = 24.0;

    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        var color = values.Count > 0 && values[0] is ISolidColorBrush brush
            ? brush.Color
            : Color.FromRgb(0xCC, 0xCC, 0xCC);

        var thickness = values.Count > 1 && values[1] is double t && t > 0 ? t : 1.7;
        var width = values.Count > 2 && values[2] is double w && w > 0 && !double.IsNaN(w) ? w : ViewBox;

        var strokeWidth = thickness * ViewBox / width;

        var hex = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        var sw = strokeWidth.ToString("0.###", CultureInfo.InvariantCulture);
        return $"* {{ stroke: {hex}; stroke-width: {sw}; }}";
    }
}
