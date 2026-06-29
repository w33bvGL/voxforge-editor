using System.Text.Json;
using VoxForge.App.Models;

namespace VoxForge.App.Services;

public interface ISettingsStore
{
    AppSettings Current { get; }

    event EventHandler? Changed;

    void Save(AppSettings settings);
}

public sealed class SettingsStore : ISettingsStore
{
    private readonly string _path;

    public SettingsStore(string? path = null)
    {
        _path = path ?? AppPaths.SettingsFile;
        Current = Load();
    }

    public AppSettings Current { get; private set; }

    public event EventHandler? Changed;

    public void Save(AppSettings settings)
    {
        Current = settings;
        try
        {
            using var stream = File.Create(_path);
            JsonSerializer.Serialize(stream, settings, AppJsonContext.Default.AppSettings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path))
                return new AppSettings();

            using var stream = File.OpenRead(_path);
            return JsonSerializer.Deserialize(stream, AppJsonContext.Default.AppSettings)
                   ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }
}
