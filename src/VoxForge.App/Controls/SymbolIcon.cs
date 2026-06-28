using Avalonia;
using Avalonia.Controls.Primitives;

namespace VoxForge.App.Controls;

/// <summary>
/// Renders a Lucide icon by name (e.g. <c>Icon="house"</c>) from the vendored SVGs in
/// <c>Assets/Icons/lucide/</c>. The template hosts an <c>Avalonia.Svg.Skia</c> Svg control;
/// tint follows <see cref="Avalonia.Controls.Primitives.TemplatedControl.Foreground"/> via
/// CSS, so the usual Foreground state styles keep working. See Themes/Controls.axaml.
/// </summary>
public sealed class SymbolIcon : TemplatedControl
{
    public static readonly StyledProperty<string?> IconProperty =
        AvaloniaProperty.Register<SymbolIcon, string?>(nameof(Icon));

    /// <summary>Desired stroke weight in rendered pixels (size-independent). Lucide's native
    /// weight is ~1.7px at these sizes; the template converts it to SVG units.</summary>
    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<SymbolIcon, double>(nameof(StrokeThickness), 1.7);

    /// <summary>Lucide icon name (file stem under Assets/Icons/lucide), or an explicit avares path.</summary>
    public string? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }
}
