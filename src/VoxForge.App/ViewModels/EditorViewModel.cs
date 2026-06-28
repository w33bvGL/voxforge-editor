using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia.Media;
using VoxForge.App.Editor;
using VoxForge.App.Models;
using VoxForge.App.Mvvm;
using VoxForge.App.Services;
using VoxForge.App.ViewModels.Editor;
using VoxForge.Core.Voxels;
using VoxForge.Render;

namespace VoxForge.App.ViewModels;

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
    private readonly AsyncRelayCommand _saveCommand;
    private readonly RelayCommand _removeLayerCommand;
    private readonly RelayCommand _undoCommand;
    private readonly RelayCommand _redoCommand;

    private EditorTool _selectedTool;
    private LayerViewModel? _selectedLayer;
    private bool _hasUnsavedChanges;
    private int _layerCounter = 1;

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

        _hasUnsavedChanges = !project.IsSaved;
        ShowGrid = settings.Current.ShowViewportGrid;
        ShowAxes = settings.Current.ShowViewportAxes;

        Workspace = new VoxelWorkspace(project.Dimensions.Width, project.Dimensions.Height, project.Dimensions.Depth);
        Workspace.HistoryChanged += OnHistoryChanged;
        SyncActiveVoxel();
        Palette.PropertyChanged += OnPaletteChanged;

        _selectedTool = Tools.First();
        Layers.Add(new LayerViewModel("Layer 1"));
        _selectedLayer = Layers[0];

        _saveCommand = new AsyncRelayCommand(SaveAsync);
        _removeLayerCommand = new RelayCommand(RemoveLayer, () => Layers.Count > 1 && _selectedLayer is not null);
        _undoCommand = new RelayCommand(Workspace.Undo, () => Workspace.CanUndo);
        _redoCommand = new RelayCommand(Workspace.Redo, () => Workspace.CanRedo);

        HomeCommand = new RelayCommand(GoHome);
        SettingsCommand = new RelayCommand(_navigation.ToSettings);
        AddLayerCommand = new RelayCommand(AddLayer);
        ExportCommand = new AsyncRelayCommand(ExportAsync);
    }

    public VoxelProject Project { get; }

    /// <summary>The live editing model the viewport binds to: voxel data, history and tools.</summary>
    public VoxelWorkspace Workspace { get; }

    /// <summary>Kind of the selected tool — bound to the viewport so input dispatches correctly.</summary>
    public EditorToolKind ActiveToolKind => _selectedTool.Kind;

    public PaletteViewModel Palette { get; } = new();

    public IReadOnlyList<EditorTool> Tools { get; } = EditorTool.All;

    public ObservableCollection<LayerViewModel> Layers { get; } = [];

    public bool ShowGrid { get; }

    public bool ShowAxes { get; }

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
            await _projects.SaveAsync(Project, path);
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
        Palette.PropertyChanged -= OnPaletteChanged;
        Workspace.HistoryChanged -= OnHistoryChanged;
        // The GL chunk buffers are owned by the ViewportControl and released on its GL-deinit.
    }
}
