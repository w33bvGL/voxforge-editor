namespace VoxForge.App.Models;

/// <summary>
/// Serialized form of a single solid <c>Chunk</c>: its grid address plus the palette/index payload,
/// mirroring Core's storage (palette of distinct voxel types + one index byte per cell). This is what
/// turns a <c>.vfx</c> from a header-only file into one that actually round-trips the model.
/// </summary>
public sealed class ChunkRecord
{
    public int X { get; set; }

    public int Y { get; set; }

    public int Z { get; set; }

    /// <summary>Palette entries, index-aligned with <see cref="Indices"/>. Slot 0 is air.</summary>
    public List<PaletteEntry> Palette { get; set; } = [];

    /// <summary>One palette index per cell (32³ = 32768 bytes). Serialized as base64.</summary>
    public byte[] Indices { get; set; } = [];
}

/// <summary>Serialized <c>VoxelType</c>: colour + material parameters.</summary>
public sealed class PaletteEntry
{
    public uint Color { get; set; }

    public byte Material { get; set; }

    public byte Roughness { get; set; }

    public byte Metallic { get; set; }
}
