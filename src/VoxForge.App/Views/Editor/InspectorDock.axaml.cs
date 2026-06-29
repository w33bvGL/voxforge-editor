using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace VoxForge.App.Views.Editor;

public partial class InspectorDock : UserControl
{
    private ToggleButton[] _tabs = null!;
    private Control[] _panels = null!;

    public InspectorDock()
    {
        InitializeComponent();

        _tabs = [BtnPalette, BtnLayers, BtnAnimation, BtnStats, BtnAi];
        _panels = [PaletteContent, LayersContent, AnimationContent, StatsContent, AiContent];

        for (var i = 0; i < _tabs.Length; i++)
        {
            var index = i;
            _tabs[i].Click += (_, _) => SelectTab(index);
        }
    }

    private void SelectTab(int index)
    {
        for (var i = 0; i < _tabs.Length; i++)
        {
            _tabs[i].IsChecked = i == index;
            _panels[i].IsVisible = i == index;
        }
    }
}
