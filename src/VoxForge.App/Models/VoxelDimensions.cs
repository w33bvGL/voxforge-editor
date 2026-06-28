namespace VoxForge.App.Models;

public readonly record struct VoxelDimensions(int Width, int Height, int Depth)
{
    public const int Min = 8;
    public const int Max = 512;

    public long Volume => (long)Width * Height * Depth;

    public string VolumeLabel => Volume switch
    {
        >= 1_000_000 => $"{Volume / 1_000_000d:0.#}M",
        >= 1_000 => $"{Volume / 1_000d:0.#}K",
        _ => Volume.ToString(),
    };

    public override string ToString() => $"{Width} × {Height} × {Depth}";

    public bool IsValid =>
        Width is >= Min and <= Max &&
        Height is >= Min and <= Max &&
        Depth is >= Min and <= Max;

    public static VoxelDimensions Cube(int size) => new(size, size, size);
}
