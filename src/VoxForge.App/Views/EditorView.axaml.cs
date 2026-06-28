using Avalonia.Controls;
using Avalonia.Interactivity;
using VoxForge.App.ViewModels;

namespace VoxForge.App.Views;

public partial class EditorView : UserControl
{
    private bool _wired;

    public EditorView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (_wired)
            return;
        _wired = true;

        // The colour picker lives in the GL control; route its samples back to the palette VM.
        Viewport.ColorPicked += packed =>
        {
            if (DataContext is EditorViewModel vm)
                vm.ApplyPickedColor(packed);
        };
    }

    private void OnFrameClick(object? sender, RoutedEventArgs e) => Viewport.FrameCamera();
}
