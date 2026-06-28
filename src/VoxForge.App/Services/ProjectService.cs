using System.Text.Json;
using VoxForge.App.Models;

namespace VoxForge.App.Services;

/// <summary>Thrown when a <c>.vfx</c> file can't be read as a VoxForge project.</summary>
public sealed class ProjectLoadException(string message, Exception? inner = null)
    : Exception(message, inner);

public interface IProjectService
{
    string FileExtension { get; }

    /// <summary>Creates an in-memory project (not yet written to disk).</summary>
    VoxelProject Create(string name, VoxelDimensions dimensions);

    /// <summary>Writes the project to <paramref name="filePath"/> and records the path on it.</summary>
    Task SaveAsync(VoxelProject project, string filePath);

    Task<VoxelProject> OpenAsync(string filePath);
}

/// <summary>
/// Reads/writes the <c>.vfx</c> project file. For now a file is a single JSON manifest
/// (header only); the chunk/palette payload is appended here once Core's scene graph exists.
/// </summary>
public sealed class ProjectService : IProjectService
{
    public string FileExtension => ".vfx";

    public VoxelProject Create(string name, VoxelDimensions dimensions)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Project name must not be empty.", nameof(name));
        if (!dimensions.IsValid)
            throw new ArgumentOutOfRangeException(nameof(dimensions), dimensions, "Dimensions out of range.");

        return new VoxelProject
        {
            Name = name.Trim(),
            Dimensions = dimensions,
        };
    }

    public async Task SaveAsync(VoxelProject project, string filePath)
    {
        project.ModifiedUtc = DateTime.UtcNow;
        var manifest = ProjectManifest.From(project);

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, manifest, AppJsonContext.Default.ProjectManifest)
            .ConfigureAwait(false);

        project.FilePath = filePath;
    }

    public async Task<VoxelProject> OpenAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new ProjectLoadException($"File not found: {filePath}");

        ProjectManifest? manifest;
        try
        {
            await using var stream = File.OpenRead(filePath);
            manifest = await JsonSerializer
                .DeserializeAsync(stream, AppJsonContext.Default.ProjectManifest)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            throw new ProjectLoadException($"'{Path.GetFileName(filePath)}' is not a valid VoxForge project.", ex);
        }

        if (manifest is null)
            throw new ProjectLoadException($"'{Path.GetFileName(filePath)}' is empty.");

        if (manifest.FormatVersion > ProjectManifest.CurrentFormatVersion)
            throw new ProjectLoadException(
                $"'{manifest.Name}' was made with a newer version of VoxForge (format v{manifest.FormatVersion}).");

        return new VoxelProject
        {
            Name = manifest.Name,
            FilePath = filePath,
            Dimensions = manifest.ToDimensions(),
            CreatedUtc = manifest.CreatedUtc,
            ModifiedUtc = manifest.ModifiedUtc,
        };
    }
}
