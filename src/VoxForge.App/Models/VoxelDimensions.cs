namespace VoxForge.App.Models;

/// <summary>
/// The voxel extent of a project, in voxels along each axis.
/// Bounds mirror DESIGN.md: a chunk is 32³ and the data model targets up to 512³.
/// </summary>
public readonly record struct VoxelDimensions(int Width, int Height, int Depth)
{
    public const int Min = 8;
    public const int Max = 512;

    public long Volume => (long)Width * Height * Depth;

    /// <summary>Voxel count expressed for the UI, e.g. "2.1M".</summary>
    public string VolumeLabel => Volume switch
    {
        >= 1_000_000 => $"{Volume / 1_000_000d:0.#}M",
        >= 1_000 => $"{Volume / 1_000d:0.#}K",
        _ => Volume.ToString(),
    };

    public override string ToString() => $"{Width} × {Height} × {Depth}";

    /// <summary>True when every axis is within <see cref="Min"/>…<see cref="Max"/>.</summary>
    public bool IsValid =>
        Width is >= Min and <= Max &&
        Height is >= Min and <= Max &&
        Depth is >= Min and <= Max;

    public static VoxelDimensions Cube(int size) => new(size, size, size);
}
