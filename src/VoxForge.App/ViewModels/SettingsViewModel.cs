using System.Diagnostics;
using System.Windows.Input;
using VoxForge.AI;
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
    private bool _showGizmo;
    private string _gizmoCorner;
    private AppLanguage _language;
    private string _selectedSection = "editor";

    private string _aiProvider;
    private string _anthropicApiKey;
    private string _openAiApiKey;
    private string _geminiApiKey;
    private string _openRouterApiKey;
    private string _grokApiKey;
    private string _anthropicModel;
    private string _openAiModel;
    private string _geminiModel;
    private string _openRouterModel;
    private string _grokModel;

    public SettingsViewModel(INavigationService navigation, ISettingsStore store)
    {
        _store = store;

        var s = store.Current;
        _defaultProjectSize = s.DefaultProjectSize;
        _showViewportGrid = s.ShowViewportGrid;
        _showViewportAxes = s.ShowViewportAxes;
        _showGizmo = s.ShowGizmo;
        _gizmoCorner = s.GizmoCorner;
        _language = AppLanguage.FromCode(s.Language);

        _aiProvider = s.AiProvider;
        _anthropicApiKey = s.AnthropicApiKey;
        _openAiApiKey = s.OpenAiApiKey;
        _geminiApiKey = s.GeminiApiKey;
        _openRouterApiKey = s.OpenRouterApiKey;
        _grokApiKey = s.GrokApiKey;
        _anthropicModel = s.AnthropicModel;
        _openAiModel = s.OpenAiModel;
        _geminiModel = s.GeminiModel;
        _openRouterModel = s.OpenRouterModel;
        _grokModel = s.GrokModel;
        NormalizeCurrentModel();

        BackCommand = new RelayCommand(navigation.Back);
        SelectSectionCommand = new RelayCommand<string>(key => SelectedSection = key ?? "editor");
        OpenDataDirectoryCommand = new RelayCommand(OpenDataDirectory);
    }

    public IReadOnlyList<int> SizePresets { get; } = [16, 32, 64, 128, 256];

    public IReadOnlyList<AppLanguage> Languages => AppLanguage.All;

    public IReadOnlyList<string> GizmoCorners { get; } = ["TopLeft", "TopRight", "BottomLeft", "BottomRight"];

    public IReadOnlyList<string> AiProviders { get; } = ["None", "Anthropic", "OpenAI", "Gemini", "OpenRouter", "Grok"];

    public string SelectedSection
    {
        get => _selectedSection;
        set
        {
            if (SetField(ref _selectedSection, value))
            {
                OnPropertyChanged(nameof(IsEditorSelected));
                OnPropertyChanged(nameof(IsLanguageSelected));
                OnPropertyChanged(nameof(IsStorageSelected));
                OnPropertyChanged(nameof(IsAiSelected));
            }
        }
    }

    public bool IsEditorSelected => _selectedSection == "editor";
    public bool IsLanguageSelected => _selectedSection == "language";
    public bool IsStorageSelected => _selectedSection == "storage";
    public bool IsAiSelected => _selectedSection == "ai";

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

    public bool ShowGizmo
    {
        get => _showGizmo;
        set { if (SetField(ref _showGizmo, value)) SaveSilent(); }
    }

    public string GizmoCorner
    {
        get => _gizmoCorner;
        set { if (SetField(ref _gizmoCorner, value)) SaveSilent(); }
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

    // ── AI ───────────────────────────────────────────────────────────────────────────────────

    public string AiProvider
    {
        get => _aiProvider;
        set
        {
            if (SetField(ref _aiProvider, value))
            {
                // Guarantee the model select is never blank: snap to a valid model for the provider.
                NormalizeCurrentModel();
                SaveSilent();
                OnPropertyChanged(nameof(IsProviderSelected));
                OnPropertyChanged(nameof(CurrentModels));
                OnPropertyChanged(nameof(CurrentApiKey));
                OnPropertyChanged(nameof(CurrentModel));
            }
        }
    }

    /// <summary>If the stored model isn't offered for the active provider, fall back to the first one.</summary>
    private void NormalizeCurrentModel()
    {
        var models = CurrentModels;
        if (models.Count == 0 || models.Contains(CurrentModel))
            return;

        switch (_aiProvider)
        {
            case "OpenAI": _openAiModel = models[0]; break;
            case "Gemini": _geminiModel = models[0]; break;
            case "OpenRouter": _openRouterModel = models[0]; break;
            case "Grok": _grokModel = models[0]; break;
            default: _anthropicModel = models[0]; break;
        }
    }

    /// <summary>True once a real provider (not "None") is chosen — gates the key/model card.</summary>
    public bool IsProviderSelected => _aiProvider is "Anthropic" or "OpenAI" or "Gemini" or "OpenRouter" or "Grok";

    /// <summary>Models offered for the active provider.</summary>
    public IReadOnlyList<string> CurrentModels => AiCatalog.For(_aiProvider);

    /// <summary>API key for the active provider, routed to its own backing field.</summary>
    public string CurrentApiKey
    {
        get => _aiProvider switch
        {
            "OpenAI" => _openAiApiKey,
            "Gemini" => _geminiApiKey,
            "OpenRouter" => _openRouterApiKey,
            "Grok" => _grokApiKey,
            _ => _anthropicApiKey,
        };
        set
        {
            var changed = _aiProvider switch
            {
                "OpenAI" => SetField(ref _openAiApiKey, value),
                "Gemini" => SetField(ref _geminiApiKey, value),
                "OpenRouter" => SetField(ref _openRouterApiKey, value),
                "Grok" => SetField(ref _grokApiKey, value),
                _ => SetField(ref _anthropicApiKey, value),
            };
            if (changed)
                SaveSilent();
        }
    }

    /// <summary>Selected model for the active provider, routed to its own backing field.</summary>
    public string CurrentModel
    {
        get => _aiProvider switch
        {
            "OpenAI" => _openAiModel,
            "Gemini" => _geminiModel,
            "OpenRouter" => _openRouterModel,
            "Grok" => _grokModel,
            _ => _anthropicModel,
        };
        set
        {
            if (value is null)
                return;
            var changed = _aiProvider switch
            {
                "OpenAI" => SetField(ref _openAiModel, value),
                "Gemini" => SetField(ref _geminiModel, value),
                "OpenRouter" => SetField(ref _openRouterModel, value),
                "Grok" => SetField(ref _grokModel, value),
                _ => SetField(ref _anthropicModel, value),
            };
            if (changed)
                SaveSilent();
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
            ShowGizmo = _showGizmo,
            GizmoCorner = _gizmoCorner,
            AiProvider = _aiProvider,
            AnthropicApiKey = _anthropicApiKey,
            OpenAiApiKey = _openAiApiKey,
            GeminiApiKey = _geminiApiKey,
            OpenRouterApiKey = _openRouterApiKey,
            GrokApiKey = _grokApiKey,
            AnthropicModel = _anthropicModel,
            OpenAiModel = _openAiModel,
            GeminiModel = _geminiModel,
            OpenRouterModel = _openRouterModel,
            GrokModel = _grokModel,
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
