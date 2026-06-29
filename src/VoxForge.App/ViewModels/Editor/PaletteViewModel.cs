using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Avalonia.Media;
using VoxForge.App.Mvvm;

namespace VoxForge.App.ViewModels.Editor;

/// <summary>A single colour cell in the palette.</summary>
public sealed class PaletteSwatch(Color color)
{
    public Color Color { get; } = color;
    public IBrush Brush { get; } = new SolidColorBrush(color);
    public string Hex { get; } = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
}

public sealed class PaletteViewModel : ViewModelBase
{
    private const int MaxRecent = 10;

    private PaletteSwatch _selected;
    private Color _pickedColor = Color.Parse("#FF7A2E");
    private IBrush _pickedBrush = new SolidColorBrush(Color.Parse("#FF7A2E"));
    private string _newColorHex = "#FF7A2E";

    public PaletteViewModel()
    {
        foreach (var color in BuildDefaultPalette())
            Swatches.Add(new PaletteSwatch(color));

        _selected = Swatches[0];

        AddColorCommand = new RelayCommand(AddColor, CanAddColor);
        AddPickedColorCommand = new RelayCommand(AddPickedColor);
        SelectCommand = new RelayCommand<PaletteSwatch>(s => SelectedSwatch = s ?? SelectedSwatch);

        RecentColors.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasRecentColors));
            OnPropertyChanged(nameof(HasNoRecentColors));
        };
        ModelColors.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasModelColors));
            OnPropertyChanged(nameof(HasNoModelColors));
        };
    }

    public ObservableCollection<PaletteSwatch> Swatches { get; } = [];
    public ObservableCollection<PaletteSwatch> RecentColors { get; } = [];
    public ObservableCollection<PaletteSwatch> ModelColors { get; } = [];

    public bool HasRecentColors => RecentColors.Count > 0;
    public bool HasNoRecentColors => RecentColors.Count == 0;
    public bool HasModelColors => ModelColors.Count > 0;
    public bool HasNoModelColors => ModelColors.Count == 0;

    public PaletteSwatch SelectedSwatch
    {
        get => _selected;
        set
        {
            if (SetField(ref _selected, value))
            {
                OnPropertyChanged(nameof(SelectedHex));
                OnPropertyChanged(nameof(SelectedBrush));
                PushRecent(value);
            }
        }
    }

    public string SelectedHex => _selected.Hex;
    public IBrush SelectedBrush => _selected.Brush;

    // ── Colour picker state ──────────────────────────────────────────────────

    public Color PickedColor
    {
        get => _pickedColor;
        set
        {
            if (SetField(ref _pickedColor, value))
            {
                _pickedBrush = new SolidColorBrush(value);
                OnPropertyChanged(nameof(PickedBrush));
                OnPropertyChanged(nameof(PickedR));
                OnPropertyChanged(nameof(PickedG));
                OnPropertyChanged(nameof(PickedB));
            }
        }
    }

    public IBrush PickedBrush => _pickedBrush;

    public double PickedR
    {
        get => _pickedColor.R;
        set => PickedColor = Color.FromRgb((byte)Math.Round(Math.Clamp(value, 0, 255)), _pickedColor.G, _pickedColor.B);
    }

    public double PickedG
    {
        get => _pickedColor.G;
        set => PickedColor = Color.FromRgb(_pickedColor.R, (byte)Math.Round(Math.Clamp(value, 0, 255)), _pickedColor.B);
    }

    public double PickedB
    {
        get => _pickedColor.B;
        set => PickedColor = Color.FromRgb(_pickedColor.R, _pickedColor.G, (byte)Math.Round(Math.Clamp(value, 0, 255)));
    }

    // ── Hex quick-add ────────────────────────────────────────────────────────

    public string NewColorHex
    {
        get => _newColorHex;
        set
        {
            if (SetField(ref _newColorHex, value))
                ((RelayCommand)AddColorCommand).RaiseCanExecuteChanged();
        }
    }

    public ICommand AddColorCommand { get; }
    public ICommand AddPickedColorCommand { get; }
    public ICommand SelectCommand { get; }

    private bool CanAddColor() => TryParse(_newColorHex, out _);

    private void AddColor()
    {
        if (TryParse(_newColorHex, out var color))
            AddAndSelect(color);
    }

    private void AddPickedColor() => AddAndSelect(_pickedColor);

    private void AddAndSelect(Color color)
    {
        var existing = Swatches.FirstOrDefault(s => s.Color == color);
        if (existing != null)
        {
            SelectedSwatch = existing;
            return;
        }
        var swatch = new PaletteSwatch(color);
        Swatches.Add(swatch);
        SelectedSwatch = swatch;
    }

    private void PushRecent(PaletteSwatch swatch)
    {
        var existing = RecentColors.FirstOrDefault(s => s.Color == swatch.Color);
        if (existing != null)
            RecentColors.Remove(existing);
        RecentColors.Insert(0, swatch);
        while (RecentColors.Count > MaxRecent)
            RecentColors.RemoveAt(RecentColors.Count - 1);
    }

    private static bool TryParse(string? hex, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(hex))
            return false;

        var text = hex.Trim().TrimStart('#');
        if (text.Length is not (6 or 8) || !uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
            return false;

        try
        {
            color = Color.Parse(hex.StartsWith('#') ? hex : "#" + text);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static IEnumerable<Color> BuildDefaultPalette()
    {
        for (var i = 0; i < 8; i++)
        {
            var v = (byte)(i * 255 / 7);
            yield return Color.FromRgb(v, v, v);
        }

        double[] hues = [22, 45, 90, 150, 200, 250, 290, 330];
        double[] values = [0.45, 0.6, 0.75, 0.9, 1.0];
        foreach (var hue in hues)
            foreach (var value in values)
                yield return FromHsv(hue, 0.72, value);
    }

    private static Color FromHsv(double h, double s, double v)
    {
        var c = v * s;
        var x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        var m = v - c;
        var (r, g, b) = h switch
        {
            < 60 => (c, x, 0d),
            < 120 => (x, c, 0d),
            < 180 => (0d, c, x),
            < 240 => (0d, x, c),
            < 300 => (x, 0d, c),
            _ => (c, 0d, x),
        };
        return Color.FromRgb((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }
}
