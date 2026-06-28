using System.ComponentModel;
using System.Text.Json;
using Avalonia.Platform;
using VoxForge.App.Services;

namespace VoxForge.App.Localization;

public interface ILocalizer : INotifyPropertyChanged
{
    AppLanguage Current { get; }

    string this[string key] { get; }

    void Switch(AppLanguage language);
}

public sealed class Localizer : ILocalizer
{
    public static Localizer Instance { get; } = new();

    private static readonly IReadOnlyDictionary<string, string> Empty =
        new Dictionary<string, string>();

    private readonly IReadOnlyDictionary<string, string> _fallback; // English
    private IReadOnlyDictionary<string, string> _strings;

    private Localizer()
    {
        _fallback = Load(AppLanguage.English);
        _strings = _fallback;
        Current = AppLanguage.English;
    }

    public AppLanguage Current { get; private set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string this[string key] =>
        _strings.TryGetValue(key, out var s) ? s
        : _fallback.TryGetValue(key, out var f) ? f
        : key;

    public void Switch(AppLanguage language)
    {
        if (language == Current)
            return;

        _strings = language == AppLanguage.English ? _fallback : Load(language);
        Current = language;

        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Current)));
    }

    private static IReadOnlyDictionary<string, string> Load(AppLanguage language)
    {
        try
        {
            var uri = new Uri($"avares://VoxForge.App/Assets/i18n/{language.Code}.json");
            using var stream = AssetLoader.Open(uri);
            return JsonSerializer.Deserialize(stream, AppJsonContext.Default.DictionaryStringString)
                   ?? Empty;
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return Empty;
        }
    }
}
