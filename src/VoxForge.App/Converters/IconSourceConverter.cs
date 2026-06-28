using System.Globalization;
using Avalonia.Data.Converters;

namespace VoxForge.App.Converters;

/// <summary>
/// Maps a bare Lucide icon name (e.g. "house") to the <c>avares://</c> path of its SVG
/// under <c>Assets/Icons/lucide/</c>. The SVG files are the source of truth — vendored
/// verbatim from https://lucide.dev (ISC license) — so there is no path data in the repo.
/// A value that already looks like a path (contains '/' or ends in ".svg") is passed through.
/// </summary>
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
