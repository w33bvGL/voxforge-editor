using System.Collections.ObjectModel;
using System.Windows.Input;
using VoxForge.App.Models;
using VoxForge.App.Mvvm;

namespace VoxForge.App.ViewModels;

/// <summary>
/// Backs the New Project dialog: a name, a size-preset gallery, and editable W/H/D.
/// Raises <see cref="CloseRequested"/> with the result (or null on cancel) for the view to act on.
/// </summary>
public sealed class NewProjectViewModel : ViewModelBase
{
    private readonly RelayCommand _createCommand;
    private string _name = "Untitled";
    private int _width;
    private int _height;
    private int _depth;
    private bool _linkAxes = true;
    private ProjectTemplate? _selectedTemplate;
    private bool _applyingPreset;

    public NewProjectViewModel(int defaultSize = 32)
    {
        var size = Math.Clamp(defaultSize, VoxelDimensions.Min, VoxelDimensions.Max);
        _width = _height = _depth = size;

        _createCommand = new RelayCommand(Confirm, () => IsValid);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(null));

        _selectedTemplate = Templates.FirstOrDefault(t => t.Dimensions == Dimensions);
    }

    /// <summary>Raised on confirm (with a result) or cancel (with null).</summary>
    public event Action<NewProjectResult?>? CloseRequested;

    public ObservableCollection<ProjectTemplate> Templates { get; } = new(ProjectTemplate.Defaults);

    public string Name
    {
        get => _name;
        set
        {
            if (SetField(ref _name, value))
                RevalidateName();
        }
    }

    public int Width
    {
        get => _width;
        set => SetAxis(Axis.Width, value);
    }

    public int Height
    {
        get => _height;
        set => SetAxis(Axis.Height, value);
    }

    public int Depth
    {
        get => _depth;
        set => SetAxis(Axis.Depth, value);
    }

    /// <summary>When on, editing any axis keeps the volume a cube.</summary>
    public bool LinkAxes
    {
        get => _linkAxes;
        set
        {
            if (SetField(ref _linkAxes, value) && value)
                SetAxis(Axis.Width, _width); // collapse to a cube using the leading axis
        }
    }

    public ProjectTemplate? SelectedTemplate
    {
        get => _selectedTemplate;
        set
        {
            if (!SetField(ref _selectedTemplate, value) || value is null)
                return;

            _applyingPreset = true;
            try
            {
                SetAxisField(Axis.Width, value.Dimensions.Width);
                SetAxisField(Axis.Height, value.Dimensions.Height);
                SetAxisField(Axis.Depth, value.Dimensions.Depth);
            }
            finally
            {
                _applyingPreset = false;
            }

            DimensionsChanged();
        }
    }

    public VoxelDimensions Dimensions => new(_width, _height, _depth);

    public string VolumeLabel => $"{Dimensions.VolumeLabel} voxels";

    public bool IsValid => !string.IsNullOrWhiteSpace(_name) && Dimensions.IsValid;

    public ICommand CreateCommand => _createCommand;

    public ICommand CancelCommand { get; }

    private enum Axis { Width, Height, Depth }

    private void SetAxis(Axis axis, int value)
    {
        value = Math.Clamp(value, VoxelDimensions.Min, VoxelDimensions.Max);

        if (_linkAxes && !_applyingPreset)
        {
            SetAxisField(Axis.Width, value);
            SetAxisField(Axis.Height, value);
            SetAxisField(Axis.Depth, value);
        }
        else
        {
            SetAxisField(axis, value);
        }

        if (!_applyingPreset)
            DimensionsChanged();
    }

    /// <summary>Writes one axis and raises its own property change — no side effects.</summary>
    private void SetAxisField(Axis axis, int value)
    {
        switch (axis)
        {
            case Axis.Width when _width != value:
                _width = value;
                OnPropertyChanged(nameof(Width));
                break;
            case Axis.Height when _height != value:
                _height = value;
                OnPropertyChanged(nameof(Height));
                break;
            case Axis.Depth when _depth != value:
                _depth = value;
                OnPropertyChanged(nameof(Depth));
                break;
        }
    }

    private void DimensionsChanged()
    {
        OnPropertyChanged(nameof(Dimensions));
        OnPropertyChanged(nameof(VolumeLabel));
        OnPropertyChanged(nameof(IsValid));
        _createCommand.RaiseCanExecuteChanged();

        var match = Templates.FirstOrDefault(t => t.Dimensions == Dimensions);
        if (!ReferenceEquals(match, _selectedTemplate))
            SetField(ref _selectedTemplate, match, nameof(SelectedTemplate));
    }

    private void RevalidateName()
    {
        OnPropertyChanged(nameof(IsValid));
        _createCommand.RaiseCanExecuteChanged();
    }

    private void Confirm()
    {
        if (IsValid)
            CloseRequested?.Invoke(new NewProjectResult(_name.Trim(), Dimensions));
    }
}
