using System.Numerics;

namespace VoxForge.Core.Voxels;

/// <summary>
/// Address of a chunk in the world grid, measured in chunks (not voxels).
/// World voxel <c>(x,y,z)</c> lives in chunk <c>(x &gt;&gt; 5, y &gt;&gt; 5, z &gt;&gt; 5)</c>.
/// Components may be negative, so the world is unbounded in every direction.
/// </summary>
public readonly record struct ChunkPos(int X, int Y, int Z)
{
    /// <summary>World-voxel coordinate of this chunk's minimum corner.</summary>
    public readonly Vector3 Origin => new(X * Chunk.Size, Y * Chunk.Size, Z * Chunk.Size);

    /// <summary>The chunk that contains the given world-voxel coordinate.</summary>
    public static ChunkPos FromVoxel(int x, int y, int z) =>
        new(x >> Chunk.SizeLog2, y >> Chunk.SizeLog2, z >> Chunk.SizeLog2);

    public readonly ChunkPos Offset(int dx, int dy, int dz) => new(X + dx, Y + dy, Z + dz);

    public override readonly string ToString() => $"chunk({X}, {Y}, {Z})";
}
