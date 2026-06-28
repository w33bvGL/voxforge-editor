using System.Diagnostics;
using System.Windows.Input;
using VoxForge.App.Localization;
using VoxForge.App.Models;
using VoxForge.App.Mvvm;
using VoxForge.App.Services;

namespace VoxForge.App.ViewModels;

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly ISettingsStore _store;
    private int _defaultProjectSize;
    private bool _showViewportGrid;
    private bool _showViewportAxes;
    private AppLanguage _language;
    private string _selectedSection = "editor";

    public SettingsViewModel(INavigationService navigation, ISettingsStore store)
    {
        _store = store;

        var s = store.Current;
        _defaultProjectSize = s.DefaultProjectSize;
        _showViewportGrid = s.ShowViewportGrid;
        _showViewportAxes = s.ShowViewportAxes;
        _language = AppLanguage.FromCode(s.Language);

        BackCommand = new RelayCommand(navigation.Back);
        SelectSectionCommand = new RelayCommand<string>(key => SelectedSection = key ?? "editor");
        OpenDataDirectoryCommand = new RelayCommand(OpenDataDirectory);
    }

    public IReadOnlyList<int> SizePresets { get; } = [16, 32, 64, 128, 256];

    public IReadOnlyList<AppLanguage> Languages => AppLanguage.All;

    public string SelectedSection
    {
        get => _selectedSection;
        set
        {
            if (SetField(ref _selectedSection, value))
            {
                OnPropertyChanged(nameof(IsEditorSelected));
                OnPropertyChanged(nameof(IsViewportSelected));
                OnPropertyChanged(nameof(IsLanguageSelected));
                OnPropertyChanged(nameof(IsStorageSelected));
            }
        }
    }

    public bool IsEditorSelected => _selectedSection == "editor";
    public bool IsViewportSelected => _selectedSection == "viewport";
    public bool IsLanguageSelected => _selectedSection == "language";
    public bool IsStorageSelected => _selectedSection == "storage";

    public int DefaultProjectSize
    {
        get => _defaultProjectSize;
        set { if (SetField(ref _defaultProjectSize, value)) SaveSilent(); }
    }

    public bool ShowViewportGrid
    {
        get => _showViewportGrid;
        set { if (SetField(ref _showViewportGrid, value)) SaveSilent(); }
    }

    public bool ShowViewportAxes
    {
        get => _showViewportAxes;
        set { if (SetField(ref _showViewportAxes, value)) SaveSilent(); }
    }

    public AppLanguage Language
    {
        get => _language;
        set
        {
            if (SetField(ref _language, value))
            {
                Localizer.Instance.Switch(value);
                SaveSilent();
            }
        }
    }

    public string DataDirectory => AppPaths.DataDirectory;

    public ICommand BackCommand { get; }
    public ICommand SelectSectionCommand { get; }
    public ICommand OpenDataDirectoryCommand { get; }

    private void SaveSilent() =>
        _store.Save(new AppSettings
        {
            Theme = _store.Current.Theme,
            Language = _language.Code,
            DefaultProjectSize = _defaultProjectSize,
            ShowViewportGrid = _showViewportGrid,
            ShowViewportAxes = _showViewportAxes,
            MaxRecentProjects = _store.Current.MaxRecentProjects,
        });

    private static void OpenDataDirectory()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = AppPaths.DataDirectory,
                UseShellExecute = true,
            });
        }
        catch { /* ignore if OS cannot open folder */ }
    }
}
