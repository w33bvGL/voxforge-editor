using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace VoxForge.App.Converters;

/// <summary>
/// Builds the CSS that tints a monochrome Lucide SVG to match the host control.
/// Lucide files declare <c>stroke="currentColor"</c>; a CSS rule beats that presentation
/// attribute, so we override <c>stroke</c> with the control's <see cref="Avalonia.Media.IBrush"/>
/// colour — which means the existing Foreground-driven state styles (hover / selected /
/// checked) keep re-tinting the icon for free.
/// </summary>
/// <remarks>
/// Inputs (in order): Foreground brush, StrokeThickness (rendered px), Width (control px).
/// Lucide's viewBox is 24, so the stroke is converted from rendered pixels to SVG user units
/// (<c>thickness * 24 / width</c>) — this keeps the line weight constant regardless of icon
/// size instead of scaling up with the picture.
/// </remarks>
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
