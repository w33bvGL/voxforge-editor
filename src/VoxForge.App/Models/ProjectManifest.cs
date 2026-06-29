namespace VoxForge.App.Models;

public sealed class ProjectManifest
{
    public const int CurrentFormatVersion = 1;

    public int FormatVersion { get; set; } = CurrentFormatVersion;

    public required string Name { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public int Depth { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public DateTime ModifiedUtc { get; set; } = DateTime.UtcNow;

    /// <summary>The voxel payload — the solid chunks of the scene. Empty for a freshly created file.</summary>
    public List<ChunkRecord> Chunks { get; set; } = [];

    public VoxelDimensions ToDimensions() => new(Width, Height, Depth);

    public static ProjectManifest From(VoxelProject project) => new()
    {
        Name = project.Name,
        Width = project.Dimensions.Width,
        Height = project.Dimensions.Height,
        Depth = project.Dimensions.Depth,
        CreatedUtc = project.CreatedUtc,
        ModifiedUtc = project.ModifiedUtc,
    };
}
