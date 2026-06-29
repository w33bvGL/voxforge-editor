using System.Numerics;

namespace VoxForge.Core.Voxels;

/// <summary>
/// A sparse, unbounded voxel volume built from <see cref="Chunk"/>s keyed by <see cref="ChunkPos"/>.
/// Empty chunks are never allocated, so an mostly-empty 512³ scene costs a few MB rather than 128.
/// This is the single source of truth the tools mutate, the mesher reads, and the renderer follows
/// via the <see cref="DirtyChunks"/> set.
/// </summary>
public sealed class ChunkMap
{
    private readonly Dictionary<ChunkPos, Chunk> _chunks = [];
    private readonly HashSet<ChunkPos> _dirty = [];

    /// <summary>Total non-air voxels across the volume.</summary>
    public int VoxelCount { get; private set; }

    public IReadOnlyDictionary<ChunkPos, Chunk> Chunks => _chunks;

    /// <summary>Chunks whose mesh is stale since the last <see cref="ClearDirty"/>.</summary>
    public IReadOnlyCollection<ChunkPos> DirtyChunks => _dirty;

    public bool HasDirty => _dirty.Count > 0;

    public VoxelType GetVoxel(int x, int y, int z)
    {
        var pos = ChunkPos.FromVoxel(x, y, z);
        return _chunks.TryGetValue(pos, out var chunk)
            ? chunk.Get(x & Chunk.SizeMask, y & Chunk.SizeMask, z & Chunk.SizeMask)
            : VoxelType.Air;
    }

    public bool IsSolid(int x, int y, int z) => !GetVoxel(x, y, z).IsAir;

    /// <summary>Writes a voxel, updates the dirty set (including seam neighbours) and returns the old value.</summary>
    public VoxelType SetVoxel(int x, int y, int z, VoxelType type)
    {
        var pos = ChunkPos.FromVoxel(x, y, z);
        if (!_chunks.TryGetValue(pos, out var chunk))
        {
            if (type.IsAir)
                return VoxelType.Air; // nothing to clear
            chunk = new Chunk();
            _chunks[pos] = chunk;
        }

        int lx = x & Chunk.SizeMask, ly = y & Chunk.SizeMask, lz = z & Chunk.SizeMask;
        var previous = chunk.Set(lx, ly, lz, type);
        if (previous == type)
            return previous;

        if (previous.IsAir) VoxelCount++;
        else if (type.IsAir) VoxelCount--;

        MarkDirty(pos);
        MarkSeamNeighbours(pos, lx, ly, lz);

        if (chunk.IsEmpty)
            _chunks.Remove(pos); // keep the map (and meshing) sparse

        return previous;
    }

    private void MarkSeamNeighbours(ChunkPos pos, int lx, int ly, int lz)
    {
        // Editing a voxel on a chunk face exposes/hides a face on the adjacent chunk, so its mesh
        // is stale too. Only the touched faces are marked — interior edits stay local.
        if (lx == 0) MarkDirty(pos.Offset(-1, 0, 0));
        else if (lx == Chunk.SizeMask) MarkDirty(pos.Offset(1, 0, 0));
        if (ly == 0) MarkDirty(pos.Offset(0, -1, 0));
        else if (ly == Chunk.SizeMask) MarkDirty(pos.Offset(0, 1, 0));
        if (lz == 0) MarkDirty(pos.Offset(0, 0, -1));
        else if (lz == Chunk.SizeMask) MarkDirty(pos.Offset(0, 0, 1));
    }

    private void MarkDirty(ChunkPos pos) => _dirty.Add(pos);

    public void ClearDirty() => _dirty.Clear();

    /// <summary>Tight inclusive bounds of all solid voxels, or <c>null</c> when the volume is empty.</summary>
    public (Vector3 Min, Vector3 Max)? ComputeBounds()
    {
        if (_chunks.Count == 0)
            return null;

        int minX = int.MaxValue, minY = int.MaxValue, minZ = int.MaxValue;
        int maxX = int.MinValue, maxY = int.MinValue, maxZ = int.MinValue;
        var any = false;

        foreach (var (pos, chunk) in _chunks)
        {
            if (chunk.IsEmpty)
                continue;

            var ox = pos.X * Chunk.Size;
            var oy = pos.Y * Chunk.Size;
            var oz = pos.Z * Chunk.Size;
            for (var y = 0; y < Chunk.Size; y++)
                for (var z = 0; z < Chunk.Size; z++)
                    for (var x = 0; x < Chunk.Size; x++)
                    {
                        if (chunk.GetByIndex(Chunk.LocalIndex(x, y, z)).IsAir)
                            continue;
                        any = true;
                        minX = Math.Min(minX, ox + x); maxX = Math.Max(maxX, ox + x);
                        minY = Math.Min(minY, oy + y); maxY = Math.Max(maxY, oy + y);
                        minZ = Math.Min(minZ, oz + z); maxZ = Math.Max(maxZ, oz + z);
                    }
        }

        return any ? (new Vector3(minX, minY, minZ), new Vector3(maxX + 1, maxY + 1, maxZ + 1)) : null;
    }

    public void Clear()
    {
        foreach (var pos in _chunks.Keys)
            _dirty.Add(pos);
        _chunks.Clear();
        VoxelCount = 0;
    }
}
