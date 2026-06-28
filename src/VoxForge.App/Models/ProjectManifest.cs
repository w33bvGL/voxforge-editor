namespace VoxForge.App.Models;

/// <summary>
/// The header written to a <c>.vfx</c> file. Today the file is just this manifest;
/// per DESIGN.md it grows into a zip container (manifest + palette + chunk blobs).
/// <see cref="FormatVersion"/> lets the loader evolve without breaking older files.
/// </summary>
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
