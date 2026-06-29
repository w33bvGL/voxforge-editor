using VoxForge.App.Models;
using VoxForge.App.ViewModels;
using VoxForge.App.ViewModels.Editor;
using VoxForge.App.ViewModels.Settings;
using VoxForge.App.ViewModels.Welcome;

namespace VoxForge.App.Services;

public interface INavigationService
{
    object? Current { get; }

    bool CanGoBack { get; }

    void ToWelcome();

    void ToEditor(VoxelProject project);

    void ToSettings();

    void Back();
}

public sealed class NavigationService : ViewModelBase, INavigationService
{
    private readonly Stack<object> _back = new();
    private Func<WelcomeViewModel>? _welcome;
    private Func<VoxelProject, EditorViewModel>? _editor;
    private Func<SettingsViewModel>? _settings;
    private object? _current;

    public object? Current
    {
        get => _current;
        private set => SetField(ref _current, value);
    }

    public bool CanGoBack => _back.Count > 0;

    public void Configure(
        Func<WelcomeViewModel> welcome,
        Func<VoxelProject, EditorViewModel> editor,
        Func<SettingsViewModel> settings)
    {
        _welcome = welcome;
        _editor = editor;
        _settings = settings;
    }

    public void ToWelcome() => Reset(Require(_welcome)());

    public void ToEditor(VoxelProject project) => Push(Require(_editor)(project));

    public void ToSettings() => Push(Require(_settings)());

    public void Back()
    {
        if (!_back.TryPop(out var previous))
            return;

        Dispose(_current);
        SetCurrent(previous);
    }

    private void Push(object page)
    {
        if (_current is not null)
            _back.Push(_current);
        SetCurrent(page);
    }

    private void Reset(object page)
    {
        Dispose(_current);
        while (_back.TryPop(out var stacked))
            Dispose(stacked);
        SetCurrent(page);
    }

    private void SetCurrent(object page)
    {
        Current = page;
        OnPropertyChanged(nameof(CanGoBack));
    }

    private static void Dispose(object? page) => (page as IDisposable)?.Dispose();

    private static T Require<T>(T? factory) where T : class =>
        factory ?? throw new InvalidOperationException("NavigationService.Configure has not been called.");
}
