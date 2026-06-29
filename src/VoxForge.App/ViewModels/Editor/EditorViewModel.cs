using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;
using System.Windows.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using VoxForge.AI;
using VoxForge.AI.Agent;
using VoxForge.App.Editor;
using VoxForge.App.Localization;
using VoxForge.App.Models;
using VoxForge.App.Mvvm;
using VoxForge.App.Services;
using VoxForge.App.ViewModels;
using VoxForge.Core.Voxels;
using VoxForge.Render;

namespace VoxForge.App.ViewModels.Editor;

/// <summary>
/// The editor workspace: toolbar, tool palette, viewport host, and the layers/palette inspector.
/// The OpenGL viewport itself arrives with VoxForge.Render (Phase 1); everything around it is here.
/// </summary>
public sealed class EditorViewModel : ViewModelBase, IDisposable
{
    private readonly INavigationService _navigation;
    private readonly IProjectService _projects;
    private readonly IDialogService _dialogs;
    private readonly IRecentProjectsStore _recentStore;
    private readonly ISettingsStore _settings;
    private readonly AsyncRelayCommand _saveCommand;
    private readonly AsyncRelayCommand _sendChatCommand;
    private readonly RelayCommand _stopChatCommand;
    private readonly RelayCommand _clearChatCommand;
    private readonly RelayCommand _removeLayerCommand;
    private readonly RelayCommand _undoCommand;
    private readonly RelayCommand _redoCommand;

    private EditorTool _selectedTool;
    private LayerViewModel? _selectedLayer;
    private bool _hasUnsavedChanges;
    private int _layerCounter = 1;
    private string _chatInput = "";
    private bool _isAiBusy;
    private bool _useAgentMode;
    private CancellationTokenSource? _agentCts;
    private string _hoverText = "—";
    private int _triangleCount;

    private bool _showGrid;
    private bool _showAxes;
    private bool _showGizmo;
    private HorizontalAlignment _gizmoHAlignment;
    private VerticalAlignment _gizmoVAlignment;

    public EditorViewModel(
        VoxelProject project,
        INavigationService navigation,
        IProjectService projects,
        IDialogService dialogs,
        IRecentProjectsStore recentStore,
        ISettingsStore settings)
    {
        Project = project;
        _navigation = navigation;
        _projects = projects;
        _dialogs = dialogs;
        _recentStore = recentStore;

        _settings = settings;
        _useAgentMode = !string.Equals(settings.Current.AiMode, "Quick", StringComparison.OrdinalIgnoreCase);
        ChatMessages.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasChat));
            _clearChatCommand.RaiseCanExecuteChanged();
        };
        _hasUnsavedChanges = !project.IsSaved;
        ApplyViewportSettings();
        _settings.Changed += OnSettingsChanged;

        Workspace = new VoxelWorkspace(project.Dimensions.Width, project.Dimensions.Height, project.Dimensions.Depth);
        Workspace.HistoryChanged += OnHistoryChanged;

        // Populate the workspace from the opened file's voxel payload (if any). This runs before the
        // viewport binds to Workspace, so its initial meshing pass picks the loaded chunks up. We write
        // straight to the map (not through history) so the load isn't an undoable edit and doesn't mark
        // the document dirty.
        if (project.Scene is { Count: > 0 } scene)
        {
            VoxelSceneCodec.Apply(scene, Workspace.Map);
            project.Scene = null; // applied once; release it
        }

        SyncActiveVoxel();
        Palette.PropertyChanged += OnPaletteChanged;

        _selectedTool = Tools.First();
        Layers.Add(new LayerViewModel("Layer 1"));
        _selectedLayer = Layers[0];

        _saveCommand = new AsyncRelayCommand(SaveAsync);
        _sendChatCommand = new AsyncRelayCommand(SendChatAsync, () => !string.IsNullOrWhiteSpace(_chatInput) && !_isAiBusy);
        _stopChatCommand = new RelayCommand(StopChat, () => _agentCts is not null);
        _clearChatCommand = new RelayCommand(ClearChat, () => ChatMessages.Count > 0 && !_isAiBusy);
        _removeLayerCommand = new RelayCommand(RemoveLayer, () => Layers.Count > 1 && _selectedLayer is not null);
        _undoCommand = new RelayCommand(Workspace.Undo, () => Workspace.CanUndo);
        _redoCommand = new RelayCommand(Workspace.Redo, () => Workspace.CanRedo);

        HomeCommand = new RelayCommand(GoHome);
        SettingsCommand = new RelayCommand(_navigation.ToSettings);
        AddLayerCommand = new RelayCommand(AddLayer);
        ExportCommand = new AsyncRelayCommand(ExportAsync);
        FrameCommand = new RelayCommand(() => FrameRequested?.Invoke());
    }

    /// <summary>Raised by <see cref="FrameCommand"/> so the viewport host can recentre the camera.</summary>
    public event Action? FrameRequested;

    public VoxelProject Project { get; }

    /// <summary>The live editing model the viewport binds to: voxel data, history and tools.</summary>
    public VoxelWorkspace Workspace { get; }

    /// <summary>Kind of the selected tool — bound to the viewport so input dispatches correctly.</summary>
    public EditorToolKind ActiveToolKind => _selectedTool.Kind;

    public PaletteViewModel Palette { get; } = new();

    public IReadOnlyList<EditorTool> Tools { get; } = EditorTool.All;

    public ObservableCollection<LayerViewModel> Layers { get; } = [];

    public bool ShowGrid
    {
        get => _showGrid;
        private set => SetField(ref _showGrid, value);
    }

    public bool ShowAxes
    {
        get => _showAxes;
        private set => SetField(ref _showAxes, value);
    }

    // ── Viewport gizmo placement (from settings) ─────────────────────────────────────────────
    public bool ShowGizmo
    {
        get => _showGizmo;
        private set => SetField(ref _showGizmo, value);
    }

    public HorizontalAlignment GizmoHAlignment
    {
        get => _gizmoHAlignment;
        private set => SetField(ref _gizmoHAlignment, value);
    }

    public VerticalAlignment GizmoVAlignment
    {
        get => _gizmoVAlignment;
        private set => SetField(ref _gizmoVAlignment, value);
    }

    // ── AI assistant ─────────────────────────────────────────────────────────────────────────
    public ObservableCollection<AiChatMessage> ChatMessages { get; } = [];

    public bool HasChat => ChatMessages.Count > 0;

    public string ChatInput
    {
        get => _chatInput;
        set
        {
            if (SetField(ref _chatInput, value))
                _sendChatCommand.RaiseCanExecuteChanged();
        }
    }

    public bool IsAiBusy
    {
        get => _isAiBusy;
        private set
        {
            if (SetField(ref _isAiBusy, value))
            {
                OnPropertyChanged(nameof(IsAiIdle));
                _clearChatCommand.RaiseCanExecuteChanged();
                _sendChatCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsAiIdle => !_isAiBusy;

    /// <summary>True when the assistant runs the autonomous agent loop; false for the one-shot Quick mode.</summary>
    public bool UseAgentMode
    {
        get => _useAgentMode;
        set
        {
            if (!SetField(ref _useAgentMode, value))
                return;
            OnPropertyChanged(nameof(AiModeLabel));
            var s = _settings.Current;
            s.AiMode = value ? "Agent" : "Quick";
            _settings.Save(s);
        }
    }

    public string AiModeLabel =>
        Localizer.Instance[_useAgentMode ? "Editor_AiModeAgent" : "Editor_AiModeQuick"];

    public ICommand StopChatCommand => _stopChatCommand;

    public string AiProviderName => _settings.Current.AiProvider;

    public ICommand SendChatCommand => _sendChatCommand;

    public ICommand ClearChatCommand => _clearChatCommand;

    // ── Model statistics ─────────────────────────────────────────────────────────────────────
    public string FillPercentLabel
    {
        get
        {
            long total = (long)Project.Dimensions.Width * Project.Dimensions.Height * Project.Dimensions.Depth;
            return total == 0 ? "0%" : $"{Workspace.VoxelCount * 100.0 / total:0.##}%";
        }
    }

    public string ChunkCountLabel => Workspace.Map.Chunks.Count.ToString("N0");

    public EditorTool SelectedTool
    {
        get => _selectedTool;
        set
        {
            if (SetField(ref _selectedTool, value))
            {
                OnPropertyChanged(nameof(ToolName));
                OnPropertyChanged(nameof(ToolHint));
                OnPropertyChanged(nameof(ActiveToolKind));
            }
        }
    }

    public LayerViewModel? SelectedLayer
    {
        get => _selectedLayer;
        set
        {
            if (SetField(ref _selectedLayer, value))
                _removeLayerCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasUnsavedChanges
    {
        get => _hasUnsavedChanges;
        private set
        {
            if (SetField(ref _hasUnsavedChanges, value))
                OnPropertyChanged(nameof(DocumentTitle));
        }
    }

    public string DocumentTitle => HasUnsavedChanges ? $"{Project.Name} •" : Project.Name;

    public string DimensionsLabel => Project.Dimensions.ToString();

    public string VolumeLabel => Project.Dimensions.VolumeLabel;

    public string VoxelCountLabel => Workspace.VoxelCount.ToString("N0");

    public string ToolName => _selectedTool.Name;

    public string ToolHint => _selectedTool.Hint;

    public string Backend => RendererInfo.Backend;

    /// <summary>Hovered cell coordinate text, pushed up from the viewport for the status bar / HUD.</summary>
    public string HoverText
    {
        get => _hoverText;
        set => SetField(ref _hoverText, value);
    }

    /// <summary>Live triangle count of the rendered mesh, pushed up from the viewport.</summary>
    public int TriangleCount
    {
        get => _triangleCount;
        set => SetField(ref _triangleCount, value);
    }

    public ICommand FrameCommand { get; }

    public ICommand HomeCommand { get; }

    public ICommand SettingsCommand { get; }

    public ICommand SaveCommand => _saveCommand;

    public ICommand ExportCommand { get; }

    public ICommand UndoCommand => _undoCommand;

    public ICommand RedoCommand => _redoCommand;

    public ICommand AddLayerCommand { get; }

    public ICommand RemoveLayerCommand => _removeLayerCommand;

    private void OnHistoryChanged()
    {
        _undoCommand.RaiseCanExecuteChanged();
        _redoCommand.RaiseCanExecuteChanged();
        HasUnsavedChanges = true;
        OnPropertyChanged(nameof(VoxelCountLabel));
        OnPropertyChanged(nameof(FillPercentLabel));
        OnPropertyChanged(nameof(ChunkCountLabel));
    }

    private void ClearChat() => ChatMessages.Clear();

    private void StopChat() => _agentCts?.Cancel();

    private async Task SendChatAsync()
    {
        var text = _chatInput.Trim();
        if (text.Length == 0)
            return;

        var config = BuildAiConfig();
        if (!config.IsReady)
        {
            ChatMessages.Add(new AiChatMessage(false, Localizer.Instance["Editor_AiNoKey"], isError: true));
            return;
        }

        ChatMessages.Add(new AiChatMessage(true, text));
        ChatInput = "";
        IsAiBusy = true;
        try
        {
            if (_useAgentMode)
                await RunAgentAsync(text, config);
            else
                await RunQuickAsync(text, config);
        }
        catch (OperationCanceledException)
        {
            // The user pressed Stop; the partial build was already committed.
        }
        catch (Exception ex)
        {
            ChatMessages.Add(new AiChatMessage(false, ex.Message, isError: true));
        }
        finally
        {
            IsAiBusy = false;
        }
    }

    private SceneState CaptureScene()
    {
        var palette = Palette.Swatches.Select(s => s.Hex).ToList();
        return SceneState.Capture(
            Workspace.Map, Workspace.Width, Workspace.Height, Workspace.Depth,
            palette, Palette.SelectedHex);
    }

    /// <summary>Quick mode: one provider call, one parsed build plan applied as one undo step.</summary>
    private async Task RunQuickAsync(string text, AiConfig config)
    {
        var provider = AiProviderFactory.Create(config);
        var history = ChatMessages
            .Where(m => !m.IsError)
            .Select(m => new AiMessage(m.IsUser ? AiRole.User : AiRole.Assistant, m.Text))
            .ToList();
        var system = AiPrompts.System(CaptureScene());

        // ConfigureAwait(true) in the command keeps us on the UI thread, so the voxel
        // edit + meshing below run where they must.
        var reply = await provider.CompleteAsync(system, history, CancellationToken.None);

        if (BuildPlanParser.TryParse(reply, out var plan, out var prose))
        {
            var written = Workspace.ApplyVoxels(
                plan.Expand(Workspace.Width, Workspace.Height, Workspace.Depth),
                plan.ClearFirst,
                "AI build");
            var note = string.IsNullOrWhiteSpace(prose) ? plan.Summary : prose;
            if (string.IsNullOrWhiteSpace(note))
                note = Localizer.Instance["Editor_AiBuilt"];
            ChatMessages.Add(new AiChatMessage(false, $"{note}\n✓ {written:N0} {Localizer.Instance["Editor_Voxels"]}"));
        }
        else
        {
            ChatMessages.Add(new AiChatMessage(false,
                string.IsNullOrWhiteSpace(reply) ? Localizer.Instance["Editor_AiNoReply"] : reply.Trim()));
        }
    }

    /// <summary>Agent mode: an autonomous perceive→act→feedback loop running off the UI thread, with
    /// world mutations marshalled back and the whole run committed as a single undo step.</summary>
    private async Task RunAgentAsync(string goal, AiConfig config)
    {
        var provider = AgentProviderFactory.Create(config);
        var system = AgentPrompt.System(CaptureScene());
        var env = Workspace.CreateAgentEnvironment(a => Dispatcher.UIThread.Invoke(a));
        var runner = new AgentRunner(provider, env, ToolRegistry.Default(), system, new AgentOptions());
        runner.StepCompleted += OnAgentStep;

        using var cts = new CancellationTokenSource();
        _agentCts = cts;
        _stopChatCommand.RaiseCanExecuteChanged();

        AgentResult? result = null;
        try
        {
            result = await Task.Run(() => runner.RunAsync(goal, cts.Token));
        }
        finally
        {
            runner.StepCompleted -= OnAgentStep;
            _agentCts = null;
            _stopChatCommand.RaiseCanExecuteChanged();

            // Commit whatever was built — including a partial run that was stopped — as one undo step.
            var written = Workspace.CommitAgentBuild(env, "AI agent build");
            if (result is { } r)
            {
                var note = string.IsNullOrWhiteSpace(r.FinalText) ? Localizer.Instance["Editor_AiBuilt"] : r.FinalText;
                ChatMessages.Add(new AiChatMessage(false, $"{note}\n✓ {written:N0} {Localizer.Instance["Editor_Voxels"]}"));
            }
            else if (cts.IsCancellationRequested)
            {
                ChatMessages.Add(new AiChatMessage(false,
                    $"⏹ {Localizer.Instance["Editor_AiStop"]} · ✓ {written:N0} {Localizer.Instance["Editor_Voxels"]}"));
            }
        }
    }

    /// <summary>Live progress: each tool the agent runs becomes a compact transcript line.</summary>
    private void OnAgentStep(AgentStep step)
    {
        var message = step.Result.Message.Length > 240 ? step.Result.Message[..240] + "…" : step.Result.Message;
        var line = $"{(step.Result.Ok ? "›" : "⚠")} {step.ToolName}: {message}";
        if (!string.IsNullOrWhiteSpace(step.Thought))
            line = $"{step.Thought}\n{line}";
        Dispatcher.UIThread.Post(() => ChatMessages.Add(new AiChatMessage(false, line, isError: !step.Result.Ok)));
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        ApplyViewportSettings();
        OnPropertyChanged(nameof(AiProviderName));
    }

    /// <summary>Pull the viewport-related preferences from the store into bound properties.</summary>
    private void ApplyViewportSettings()
    {
        var s = _settings.Current;
        ShowGrid = s.ShowViewportGrid;
        ShowAxes = s.ShowViewportAxes;
        ShowGizmo = s.ShowGizmo;

        var corner = s.GizmoCorner ?? "TopRight";
        GizmoHAlignment = corner.Contains("Right") ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        GizmoVAlignment = corner.Contains("Top") ? VerticalAlignment.Top : VerticalAlignment.Bottom;
    }

    private AiConfig BuildAiConfig()
    {
        var s = _settings.Current;
        return s.AiProvider switch
        {
            "Anthropic" => new AiConfig(AiProviderKind.Anthropic, s.AnthropicApiKey, s.AnthropicModel),
            "OpenAI" => new AiConfig(AiProviderKind.OpenAI, s.OpenAiApiKey, s.OpenAiModel),
            "Gemini" => new AiConfig(AiProviderKind.Gemini, s.GeminiApiKey, s.GeminiModel),
            "OpenRouter" => new AiConfig(AiProviderKind.OpenRouter, s.OpenRouterApiKey, s.OpenRouterModel),
            "Grok" => new AiConfig(AiProviderKind.Grok, s.GrokApiKey, s.GrokModel),
            // "None" / unset → empty key so IsReady is false and the chat asks the user to pick one.
            _ => new AiConfig(AiProviderKind.Anthropic, "", s.AnthropicModel),
        };
    }

    private void OnPaletteChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PaletteViewModel.SelectedSwatch))
            SyncActiveVoxel();
    }

    private void SyncActiveVoxel()
    {
        var c = Palette.SelectedSwatch.Color;
        Workspace.ActiveVoxel = Workspace.ActiveVoxel with { Color = VoxelColor.Pack(c.R, c.G, c.B, c.A) };
    }

    /// <summary>Called by the viewport when the colour picker samples a voxel — selects a matching swatch.</summary>
    public void ApplyPickedColor(uint packed)
    {
        var (r, g, b, _) = VoxelColor.Unpack(packed);
        var picked = Color.FromRgb(r, g, b);
        foreach (var swatch in Palette.Swatches)
        {
            if (swatch.Color.R == picked.R && swatch.Color.G == picked.G && swatch.Color.B == picked.B)
            {
                Palette.SelectedSwatch = swatch;
                return;
            }
        }
    }

    private void GoHome()
    {
        // Edits aren't tracked yet, so there's nothing to confirm-discard.
        // Once the history stack exists this prompts on unsaved changes.
        _navigation.ToWelcome();
    }

    private async Task SaveAsync()
    {
        var path = Project.FilePath
                   ?? await _dialogs.PickSaveLocationAsync(Project.Name + _projects.FileExtension);
        if (path is null)
            return;

        try
        {
            await _projects.SaveAsync(Project, Workspace.Map, path);
            _recentStore.Touch(Project);
            HasUnsavedChanges = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await _dialogs.ShowErrorAsync("Couldn't save project", ex.Message);
        }
    }

    private Task ExportAsync() =>
        _dialogs.ShowErrorAsync(
            "Export",
            "glTF / OBJ / VOX export arrives in Phase 2, once the mesh pipeline is in place.");

    private void AddLayer()
    {
        var layer = new LayerViewModel($"Layer {++_layerCounter}");
        Layers.Add(layer);
        SelectedLayer = layer;
        _removeLayerCommand.RaiseCanExecuteChanged();
    }

    private void RemoveLayer()
    {
        if (_selectedLayer is null || Layers.Count <= 1)
            return;

        var index = Layers.IndexOf(_selectedLayer);
        Layers.Remove(_selectedLayer);
        SelectedLayer = Layers[Math.Clamp(index, 0, Layers.Count - 1)];
        _removeLayerCommand.RaiseCanExecuteChanged();
    }

    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
        Palette.PropertyChanged -= OnPaletteChanged;
        Workspace.HistoryChanged -= OnHistoryChanged;
        // The GL chunk buffers are owned by the ViewportControl and released on its GL-deinit.
    }
}
