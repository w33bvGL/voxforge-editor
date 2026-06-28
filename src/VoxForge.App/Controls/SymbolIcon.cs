using Avalonia;
using Avalonia.Controls.Primitives;

namespace VoxForge.App.Controls;

public sealed class SymbolIcon : TemplatedControl
{
    public static readonly StyledProperty<string?> IconProperty =
        AvaloniaProperty.Register<SymbolIcon, string?>(nameof(Icon));

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<SymbolIcon, double>(nameof(StrokeThickness), 1.7);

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
