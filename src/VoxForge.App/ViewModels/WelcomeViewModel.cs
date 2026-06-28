using System.Collections.ObjectModel;
using System.Reflection;
using System.Windows.Input;
using VoxForge.App.Models;
using VoxForge.App.Mvvm;
using VoxForge.App.Services;
using VoxForge.Render;

namespace VoxForge.App.ViewModels;

/// <summary>
/// The landing screen: brand, primary actions (new / open) and the recent-projects list.
/// </summary>
public sealed class WelcomeViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IRecentProjectsStore _recentStore;
    private readonly IProjectService _projects;
    private readonly IDialogService _dialogs;

    public WelcomeViewModel(
        INavigationService navigation,
        IRecentProjectsStore recentStore,
        IProjectService projects,
        IDialogService dialogs)
    {
        _navigation = navigation;
        _recentStore = recentStore;
        _projects = projects;
        _dialogs = dialogs;

        NewProjectCommand = new AsyncRelayCommand(NewProjectAsync);
        OpenProjectCommand = new AsyncRelayCommand(OpenProjectAsync);
        OpenRecentCommand = new AsyncRelayCommand<RecentProject>(OpenRecentAsync);
        RemoveRecentCommand = new RelayCommand<RecentProject>(RemoveRecent);
        OpenSettingsCommand = new RelayCommand(_navigation.ToSettings);

        ReloadRecent();
    }

    public ObservableCollection<RecentProject> Recent { get; } = [];

    public bool HasRecent => Recent.Count > 0;

    public string Tagline => "Forge voxels — model, optimise, animate, export.";

    public string Backend => RendererInfo.Backend;

    public string Version =>
        $"v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0"}";

    public ICommand NewProjectCommand { get; }

    public ICommand OpenProjectCommand { get; }

    public ICommand OpenRecentCommand { get; }

    public ICommand RemoveRecentCommand { get; }

    public ICommand OpenSettingsCommand { get; }

    private async Task NewProjectAsync()
    {
        if (await _dialogs.ShowNewProjectDialogAsync() is not { } result)
            return;

        var project = _projects.Create(result.Name, result.Dimensions);
        _navigation.ToEditor(project);
    }

    private async Task OpenProjectAsync()
    {
        if (await _dialogs.PickProjectToOpenAsync() is { } path)
            await OpenPathAsync(path);
    }

    private Task OpenRecentAsync(RecentProject? recent) =>
        recent is null ? Task.CompletedTask : OpenPathAsync(recent.FilePath);

    private async Task OpenPathAsync(string path)
    {
        try
        {
            var project = await _projects.OpenAsync(path);
            _recentStore.Touch(project);
            _navigation.ToEditor(project);
        }
        catch (ProjectLoadException ex)
        {
            // A stale entry points at a moved/corrupt file — drop it and tell the user.
            _recentStore.Remove(path);
            ReloadRecent();
            await _dialogs.ShowErrorAsync("Couldn't open project", ex.Message);
        }
    }

    private void RemoveRecent(RecentProject? recent)
    {
        if (recent is null)
            return;

        _recentStore.Remove(recent.FilePath);
        Recent.Remove(recent);
        OnPropertyChanged(nameof(HasRecent));
    }

    private void ReloadRecent()
    {
        Recent.Clear();
        foreach (var entry in _recentStore.Load())
            Recent.Add(entry);
        OnPropertyChanged(nameof(HasRecent));
    }
}
