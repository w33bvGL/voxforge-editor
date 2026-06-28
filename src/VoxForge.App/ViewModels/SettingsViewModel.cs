using System.Windows.Input;
using VoxForge.App.Localization;
using VoxForge.App.Models;
using VoxForge.App.Mvvm;
using VoxForge.App.Services;

namespace VoxForge.App.ViewModels;

/// <summary>Application preferences screen. Edits a working copy; commits on Save.</summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly ISettingsStore _store;
    private int _defaultProjectSize;
    private bool _showViewportGrid;
    private bool _showViewportAxes;
    private bool _isSaved;
    private AppLanguage _language;

    public SettingsViewModel(INavigationService navigation, ISettingsStore store)
    {
        _navigation = navigation;
        _store = store;

        var current = store.Current;
        _defaultProjectSize = current.DefaultProjectSize;
        _showViewportGrid = current.ShowViewportGrid;
        _showViewportAxes = current.ShowViewportAxes;
        _language = AppLanguage.FromCode(current.Language);

        SaveCommand = new RelayCommand(Save);
        BackCommand = new RelayCommand(navigation.Back);
    }

    public IReadOnlyList<int> SizePresets { get; } = [16, 32, 64, 128, 256];

    public IReadOnlyList<AppLanguage> Languages => AppLanguage.All;

    public int DefaultProjectSize
    {
        get => _defaultProjectSize;
        set => SetDirty(ref _defaultProjectSize, value);
    }

    public bool ShowViewportGrid
    {
        get => _showViewportGrid;
        set => SetDirty(ref _showViewportGrid, value);
    }

    public bool ShowViewportAxes
    {
        get => _showViewportAxes;
        set => SetDirty(ref _showViewportAxes, value);
    }

    public AppLanguage Language
    {
        get => _language;
        set
        {
            if (SetField(ref _language, value))
            {
                IsSaved = false;
                Localizer.Instance.Switch(value);
            }
        }
    }

    public string DataDirectory => AppPaths.DataDirectory;

    public bool IsSaved
    {
        get => _isSaved;
        private set => SetField(ref _isSaved, value);
    }

    public ICommand SaveCommand { get; }

    public ICommand BackCommand { get; }

    private void SetDirty<T>(ref T field, T value)
    {
        if (SetField(ref field, value))
            IsSaved = false;
    }

    private void Save()
    {
        _store.Save(new AppSettings
        {
            Theme = _store.Current.Theme,
            Language = _language.Code,
            DefaultProjectSize = _defaultProjectSize,
            ShowViewportGrid = _showViewportGrid,
            ShowViewportAxes = _showViewportAxes,
            MaxRecentProjects = _store.Current.MaxRecentProjects,
        });
        IsSaved = true;
    }
}
