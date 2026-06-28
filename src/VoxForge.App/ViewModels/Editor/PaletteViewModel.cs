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

/// <summary>
/// The material palette in the inspector. Ships a curated default ramp set (not a rainbow);
/// the active swatch is what the paint/box tools write. New colours can be added by hex.
/// </summary>
public sealed class PaletteViewModel : ViewModelBase
{
    private PaletteSwatch _selected;
    private string _newColorHex = "#FF7A2E";

    public PaletteViewModel()
    {
        foreach (var color in BuildDefaultPalette())
            Swatches.Add(new PaletteSwatch(color));

        _selected = Swatches[0];
        AddColorCommand = new RelayCommand(AddColor, CanAddColor);
        SelectCommand = new RelayCommand<PaletteSwatch>(s => SelectedSwatch = s ?? SelectedSwatch);
    }

    public ObservableCollection<PaletteSwatch> Swatches { get; } = [];

    public PaletteSwatch SelectedSwatch
    {
        get => _selected;
        set
        {
            if (SetField(ref _selected, value))
            {
                OnPropertyChanged(nameof(SelectedHex));
                OnPropertyChanged(nameof(SelectedBrush));
            }
        }
    }

    public string SelectedHex => _selected.Hex;

    public IBrush SelectedBrush => _selected.Brush;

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

    public ICommand SelectCommand { get; }

    private bool CanAddColor() => TryParse(_newColorHex, out _);

    private void AddColor()
    {
        if (!TryParse(_newColorHex, out var color))
            return;

        var swatch = new PaletteSwatch(color);
        Swatches.Add(swatch);
        SelectedSwatch = swatch;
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

    /// <summary>
    /// A curated default palette: neutral ramp + eight hues each in five values.
    /// Generated rather than hand-listed so it reads as deliberate, not a stock swatch grid.
    /// </summary>
    private static IEnumerable<Color> BuildDefaultPalette()
    {
        // Neutral ramp (black → white) — 8 steps.
        for (var i = 0; i < 8; i++)
        {
            var v = (byte)(i * 255 / 7);
            yield return Color.FromRgb(v, v, v);
        }

        // Hue wheel anchored on the brand orange, five values per hue.
        double[] hues = [22, 45, 90, 150, 200, 250, 290, 330];
        double[] values = [0.45, 0.6, 0.75, 0.9, 1.0];
        foreach (var hue in hues)
        {
            foreach (var value in values)
                yield return FromHsv(hue, 0.72, value);
        }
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
