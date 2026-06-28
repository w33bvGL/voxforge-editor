using Avalonia.Controls;
using VoxForge.App.Models;
using VoxForge.App.ViewModels;

namespace VoxForge.App.Views;

public partial class NewProjectDialog : Window
{
    private NewProjectViewModel? _viewModel;

    public NewProjectDialog()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.CloseRequested -= OnCloseRequested;

        _viewModel = DataContext as NewProjectViewModel;

        if (_viewModel is not null)
            _viewModel.CloseRequested += OnCloseRequested;
    }

    // The view-model decides the result; the view just closes with it.
    private void OnCloseRequested(NewProjectResult? result) => Close(result);
}
