namespace VoxForge.App.Models;

public sealed class VoxelProject
{
    public required string Name { get; init; }

    public string? FilePath { get; set; }

    public required VoxelDimensions Dimensions { get; init; }

    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;

    public DateTime ModifiedUtc { get; set; } = DateTime.UtcNow;

    public IReadOnlyList<ChunkRecord>? Scene { get; set; }

    public bool IsSaved => FilePath is not null;
}
