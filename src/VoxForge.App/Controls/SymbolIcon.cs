using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace VoxForge.App.Controls;

/// <summary>
/// Strokes a <see cref="Geometry"/> using the inherited <see cref="TemplatedControl.Foreground"/>.
/// Unlike Avalonia's <c>PathIcon</c> (which fills), this keeps our open-path line icons
/// looking like line icons, and lets them recolour on hover/checked via normal Foreground cascade.
/// </summary>
public sealed class SymbolIcon : TemplatedControl
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<SymbolIcon, Geometry?>(nameof(Data));

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<SymbolIcon, double>(nameof(StrokeThickness), 1.7);

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }
}
