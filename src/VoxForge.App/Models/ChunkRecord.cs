namespace VoxForge.App.Models;

public sealed class ChunkRecord
{
    public int X { get; set; }

    public int Y { get; set; }

    public int Z { get; set; }

    public List<PaletteEntry> Palette { get; set; } = [];

    public byte[] Indices { get; set; } = [];
}

public sealed class PaletteEntry
{
    public uint Color { get; set; }

    public byte Material { get; set; }

    public byte Roughness { get; set; }

    public byte Metallic { get; set; }
}
