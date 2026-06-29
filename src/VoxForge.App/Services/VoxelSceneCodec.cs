using VoxForge.App.Models;
using VoxForge.Core.Voxels;

namespace VoxForge.App.Services;

public static class VoxelSceneCodec
{
    public static List<ChunkRecord> Capture(ChunkMap map)
    {
        var records = new List<ChunkRecord>(map.Chunks.Count);
        foreach (var (pos, chunk) in map.Chunks)
        {
            if (chunk.IsEmpty)
                continue;

            var palette = new List<PaletteEntry>(chunk.Palette.Count);
            foreach (var type in chunk.Palette)
                palette.Add(new PaletteEntry
                {
                    Color = type.Color,
                    Material = type.Material,
                    Roughness = type.Roughness,
                    Metallic = type.Metallic,
                });

            records.Add(new ChunkRecord
            {
                X = pos.X,
                Y = pos.Y,
                Z = pos.Z,
                Palette = palette,
                Indices = chunk.Indices.ToArray(),
            });
        }

        return records;
    }

    public static void Apply(IReadOnlyList<ChunkRecord> records, ChunkMap map)
    {
        foreach (var record in records)
        {
            if (record.Indices.Length != Chunk.Volume || record.Palette.Count == 0)
                continue;

            int baseX = record.X * Chunk.Size, baseY = record.Y * Chunk.Size, baseZ = record.Z * Chunk.Size;
            for (var i = 0; i < record.Indices.Length; i++)
            {
                int slot = record.Indices[i];
                if (slot == 0 || slot >= record.Palette.Count)
                    continue;

                var entry = record.Palette[slot];
                if (entry.Material == VoxelType.Materials.Air)
                    continue;

                int x = i & Chunk.SizeMask;
                int z = (i >> Chunk.SizeLog2) & Chunk.SizeMask;
                int y = (i >> (Chunk.SizeLog2 * 2)) & Chunk.SizeMask;

                map.SetVoxel(baseX + x, baseY + y, baseZ + z,
                    new VoxelType(entry.Color, entry.Material, entry.Roughness, entry.Metallic));
            }
        }
    }
}
