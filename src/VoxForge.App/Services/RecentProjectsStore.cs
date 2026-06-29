using System.Text.Json;
using VoxForge.App.Models;

namespace VoxForge.App.Services;

public interface IRecentProjectsStore
{
    IReadOnlyList<RecentProject> Load();

    void Touch(VoxelProject project);

    void Remove(string filePath);
}

public sealed class RecentProjectsStore : IRecentProjectsStore
{
    private readonly string _path;
    private readonly int _max;

    public RecentProjectsStore(string? path = null, int max = 12)
    {
        _path = path ?? AppPaths.RecentProjectsFile;
        _max = max;
    }

    public IReadOnlyList<RecentProject> Load()
    {
        try
        {
            if (!File.Exists(_path))
                return [];

            using var stream = File.OpenRead(_path);
            var list = JsonSerializer.Deserialize(stream, AppJsonContext.Default.ListRecentProject);
            return list?
                .Where(static r => !string.IsNullOrWhiteSpace(r.FilePath))
                .OrderByDescending(static r => r.LastOpenedUtc)
                .ToList() ?? [];
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public void Touch(VoxelProject project)
    {
        if (project.FilePath is not { } path)
            return;

        var entry = new RecentProject
        {
            Name = project.Name,
            FilePath = path,
            DimensionsLabel = project.Dimensions.ToString(),
            LastOpenedUtc = DateTime.UtcNow,
        };

        var merged = Load()
            .Where(r => !PathEquals(r.FilePath, path))
            .Prepend(entry)
            .Take(_max)
            .ToList();

        Save(merged);
    }

    public void Remove(string filePath)
    {
        var remaining = Load().Where(r => !PathEquals(r.FilePath, filePath)).ToList();
        Save(remaining);
    }

    private void Save(List<RecentProject> projects)
    {
        try
        {
            using var stream = File.Create(_path);
            JsonSerializer.Serialize(stream, projects, AppJsonContext.Default.ListRecentProject);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static bool PathEquals(string a, string b) =>
        string.Equals(
            Path.GetFullPath(a),
            Path.GetFullPath(b),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
