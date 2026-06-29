using Avalonia.Controls;

namespace VoxForge.App.Views.Editor;

/// <summary>
/// Thin shell for the editor screen: a top bar, the tool rail / viewport / inspector workspace, and a
/// status bar — each a small self-contained component under <c>Views/Editor/</c>. Cross-component
/// concerns (colour picking, framing, viewport readouts) flow through the view-model, so this view
/// itself carries no behaviour.
/// </summary>
public partial class EditorView : UserControl
{
    public EditorView() => InitializeComponent();
}
