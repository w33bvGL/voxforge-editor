using System.Text.Json;
using VoxForge.App.Models;

namespace VoxForge.App.Services;

public interface ISettingsStore
{
    AppSettings Current { get; }

    void Save(AppSettings settings);
}

/// <summary>JSON-backed application settings. Loads once; a corrupt file falls back to defaults.</summary>
public sealed class SettingsStore : ISettingsStore
{
    private readonly string _path;

    public SettingsStore(string? path = null)
    {
        _path = path ?? AppPaths.SettingsFile;
        Current = Load();
    }

    public AppSettings Current { get; private set; }

    public void Save(AppSettings settings)
    {
        Current = settings;
        try
        {
            using var stream = File.Create(_path);
            JsonSerializer.Serialize(stream, settings, AppJsonContext.Default.AppSettings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best-effort persistence.
        }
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
