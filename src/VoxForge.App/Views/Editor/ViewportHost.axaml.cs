using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using VoxForge.App.Controls;
using VoxForge.App.ViewModels.Editor;

namespace VoxForge.App.Views.Editor;

/// <summary>
/// Hosts the GL viewport and its floating overlays. Keeps the viewport's view-only state (hover cell,
/// triangle count) flowing up into the view-model so the status bar stays a decoupled component, and
/// bridges the framing command back down to the control.
/// </summary>
public partial class ViewportHost : UserControl
{
    private bool _wired;
    private EditorViewModel? _vm;

    public ViewportHost()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (_wired || DataContext is not EditorViewModel vm)
            return;
        _wired = true;
        _vm = vm;

        // The colour picker lives in the GL control; route its samples back to the palette VM.
        Viewport.ColorPicked += vm.ApplyPickedColor;

        // The Frame button lives in the top bar; the VM relays the request to us.
        vm.FrameRequested += Viewport.FrameCamera;

        // Mirror the viewport's view-only readouts into the VM for the status bar.
        Viewport.PropertyChanged += OnViewportPropertyChanged;
    }

    private void OnViewportPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (_vm is null)
            return;
        if (e.Property == ViewportControl.HoverTextProperty)
            _vm.HoverText = (string)e.NewValue!;
        else if (e.Property == ViewportControl.TriangleCountProperty)
            _vm.TriangleCount = (int)e.NewValue!;
    }
}
