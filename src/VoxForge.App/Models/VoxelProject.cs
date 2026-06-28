namespace VoxForge.App.Models;

/// <summary>
/// An open project. For now this is the lightweight descriptor the UI works against;
/// the heavy <c>ChunkMap</c>/scene graph (DESIGN.md) hangs off it once Core lands.
/// </summary>
public sealed class VoxelProject
{
    public required string Name { get; init; }

    /// <summary>Absolute path to the <c>.vfx</c> file, or null for an unsaved project.</summary>
    public string? FilePath { get; set; }

    public required VoxelDimensions Dimensions { get; init; }

    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;

    public DateTime ModifiedUtc { get; set; } = DateTime.UtcNow;

    public bool IsSaved => FilePath is not null;
}
