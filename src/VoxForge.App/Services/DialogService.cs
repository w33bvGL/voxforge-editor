using Avalonia.Controls;
using Avalonia.Platform.Storage;
using VoxForge.App.Models;
using VoxForge.App.ViewModels;
using VoxForge.App.Views;

namespace VoxForge.App.Services;

public interface IDialogService
{
    Task<NewProjectResult?> ShowNewProjectDialogAsync();

    Task<string?> PickProjectToOpenAsync();

    Task<string?> PickSaveLocationAsync(string suggestedName);

    Task ShowErrorAsync(string title, string message);
}

/// <summary>
/// Owns interaction with the platform window (modal dialogs, native file pickers).
/// The active window is resolved lazily so the service can be constructed before the
/// shell window exists.
/// </summary>
public sealed class DialogService(Func<Window?> ownerProvider, ISettingsStore settings) : IDialogService
{
    private static readonly FilePickerFileType VoxForgeProject = new("VoxForge project")
    {
        Patterns = ["*.vfx"],
    };

    public async Task<NewProjectResult?> ShowNewProjectDialogAsync()
    {
        if (ownerProvider() is not { } owner)
            return null;

        var viewModel = new NewProjectViewModel(settings.Current.DefaultProjectSize);
        var dialog = new NewProjectDialog { DataContext = viewModel };
        return await dialog.ShowDialog<NewProjectResult?>(owner).ConfigureAwait(true);
    }

    public async Task<string?> PickProjectToOpenAsync()
    {
        if (StorageProvider is not { } storage)
            return null;

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open VoxForge project",
            AllowMultiple = false,
            FileTypeFilter = [VoxForgeProject],
        }).ConfigureAwait(true);

        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    public async Task<string?> PickSaveLocationAsync(string suggestedName)
    {
        if (StorageProvider is not { } storage)
            return null;

        var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save VoxForge project",
            SuggestedFileName = suggestedName,
            DefaultExtension = "vfx",
            FileTypeChoices = [VoxForgeProject],
        }).ConfigureAwait(true);

        return file?.TryGetLocalPath();
    }

    public async Task ShowErrorAsync(string title, string message)
    {
        if (ownerProvider() is not { } owner)
            return;

        var dialog = new MessageDialog { DataContext = new MessageDialogViewModel(title, message) };
        await dialog.ShowDialog(owner).ConfigureAwait(true);
    }

    private IStorageProvider? StorageProvider => ownerProvider()?.StorageProvider;
}
