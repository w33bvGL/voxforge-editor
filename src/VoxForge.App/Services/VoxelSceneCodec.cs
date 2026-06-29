using VoxForge.App.Models;
using VoxForge.Core.Voxels;

namespace VoxForge.App.Services;

/// <summary>
/// Bridges the live <see cref="ChunkMap"/> and the on-disk <see cref="ChunkRecord"/> DTOs: captures the
/// scene for saving and rebuilds it on open. The on-disk shape mirrors Core's chunk storage (palette +
/// per-cell indices), so the round-trip is lossless including each voxel's material parameters.
/// </summary>
public static class VoxelSceneCodec
{
    /// <summary>Snapshots every non-empty chunk of <paramref name="map"/> into serializable records.</summary>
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

    /// <summary>Replays <paramref name="records"/> into <paramref name="map"/> via the public voxel API.</summary>
    public static void Apply(IReadOnlyList<ChunkRecord> records, ChunkMap map)
    {
        foreach (var record in records)
        {
            // Skip anything that isn't a full, well-formed chunk payload.
            if (record.Indices.Length != Chunk.Volume || record.Palette.Count == 0)
                continue;

            int baseX = record.X * Chunk.Size, baseY = record.Y * Chunk.Size, baseZ = record.Z * Chunk.Size;
            for (var i = 0; i < record.Indices.Length; i++)
            {
                int slot = record.Indices[i];
                if (slot == 0 || slot >= record.Palette.Count)
                    continue; // air, or a dangling index — leave the cell empty

                var entry = record.Palette[slot];
                if (entry.Material == VoxelType.Materials.Air)
                    continue;

                // Invert Chunk.LocalIndex(x,y,z) = x | (z << 5) | (y << 10).
                int x = i & Chunk.SizeMask;
                int z = (i >> Chunk.SizeLog2) & Chunk.SizeMask;
                int y = (i >> (Chunk.SizeLog2 * 2)) & Chunk.SizeMask;

                map.SetVoxel(baseX + x, baseY + y, baseZ + z,
                    new VoxelType(entry.Color, entry.Material, entry.Roughness, entry.Metallic));
            }
        }
    }
}
