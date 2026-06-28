namespace VoxForge.App.ViewModels.Editor;

/// <summary>
/// One entry in the layer stack. Each layer is its own chunk map (DESIGN.md → "Система слоёв");
/// here it carries just the display/edit state the inspector needs.
/// </summary>
public sealed class LayerViewModel(string name) : ViewModelBase
{
    private string _name = name;
    private bool _isVisible = true;
    private bool _isLocked;

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public bool IsVisible
    {
        get => _isVisible;
        set => SetField(ref _isVisible, value);
    }

    public bool IsLocked
    {
        get => _isLocked;
        set => SetField(ref _isLocked, value);
    }
}
