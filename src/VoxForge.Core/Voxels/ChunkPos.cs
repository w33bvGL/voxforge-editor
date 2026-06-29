using System.Numerics;

namespace VoxForge.Core.Voxels;

public readonly record struct ChunkPos(int X, int Y, int Z)
{
    public readonly Vector3 Origin => new(X * Chunk.Size, Y * Chunk.Size, Z * Chunk.Size);

    public static ChunkPos FromVoxel(int x, int y, int z) =>
        new(x >> Chunk.SizeLog2, y >> Chunk.SizeLog2, z >> Chunk.SizeLog2);

    public readonly ChunkPos Offset(int dx, int dy, int dz) => new(X + dx, Y + dy, Z + dz);

    public override readonly string ToString() => $"chunk({X}, {Y}, {Z})";
}
