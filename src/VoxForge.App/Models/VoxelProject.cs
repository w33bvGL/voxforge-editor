namespace VoxForge.App.Models;

public sealed class VoxelProject
{
    public required string Name { get; init; }

    public string? FilePath { get; set; }

    public required VoxelDimensions Dimensions { get; init; }

    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;

    public DateTime ModifiedUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Voxel payload read from disk on open, applied to the editor's workspace once and then cleared.
    /// Null for a newly created project (which starts empty).
    /// </summary>
    public IReadOnlyList<ChunkRecord>? Scene { get; set; }

    public bool IsSaved => FilePath is not null;
}
