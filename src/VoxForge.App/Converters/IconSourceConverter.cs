using System.Globalization;
using Avalonia.Data.Converters;

namespace VoxForge.App.Converters;

public sealed class IconSourceConverter : IValueConverter
{
    public static readonly IconSourceConverter Instance = new();

    private const string Root = "avares://VoxForge.App/Assets/Icons/lucide/";

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string name || string.IsNullOrWhiteSpace(name))
            return null;

        if (name.Contains('/') || name.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
            return name;

        return Root + name + ".svg";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
