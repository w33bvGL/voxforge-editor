using Avalonia;
using Avalonia.Controls;

namespace VoxForge.App.Views.Editor;

/// <summary>
/// The consistent header band atop every inspector panel: an accent icon, an overline title and an
/// optional action slot, closed off by a hairline divider. Keeps the five panels visually uniform.
/// </summary>
public partial class PanelHeader : UserControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<PanelHeader, string?>(nameof(Title));

    public static readonly StyledProperty<string?> IconProperty =
        AvaloniaProperty.Register<PanelHeader, string?>(nameof(Icon));

    public static readonly StyledProperty<object?> ActionProperty =
        AvaloniaProperty.Register<PanelHeader, object?>(nameof(Action));

    public PanelHeader() => InitializeComponent();

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Optional trailing content (buttons) shown at the end of the header row.</summary>
    public object? Action
    {
        get => GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }
}
