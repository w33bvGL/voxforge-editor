using Avalonia.Controls;
using Avalonia.Input;
using VoxForge.App.ViewModels.Editor;

namespace VoxForge.App.Views.Editor.Panels;

public partial class AiChatPanel : UserControl
{
    public AiChatPanel() => InitializeComponent();

    // Enter sends; the model edits run on the UI thread via the view-model command.
    private void OnComposerKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            return;

        if (DataContext is EditorViewModel vm && vm.SendChatCommand.CanExecute(null))
        {
            vm.SendChatCommand.Execute(null);
            e.Handled = true;
        }
    }
}
