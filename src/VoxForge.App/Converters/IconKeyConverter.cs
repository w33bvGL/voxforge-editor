using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace VoxForge.App.Converters;

/// <summary>
/// Resolves a resource key (e.g. "IconBrush") to its <see cref="Geometry"/> from app resources,
/// letting view-models reference icons by name without depending on Avalonia types.
/// </summary>
public sealed class IconKeyConverter : IValueConverter
{
    public static readonly IconKeyConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string key &&
            Application.Current is { } app &&
            app.TryGetResource(key, app.ActualThemeVariant, out var resource))
        {
            return resource;
        }

        return null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
