using VoxForge.Core.Voxels;

namespace VoxForge.Core.Meshing;

/// <summary>
/// Turns one chunk into a renderable mesh. Kept behind an interface so the meshing strategy
/// (greedy now, binary-greedy / LOD later — DESIGN.md) can be swapped without touching the
/// renderer or the edit loop.
/// </summary>
public interface IChunkMesher
{
    /// <summary>
    /// Meshes the chunk at <paramref name="pos"/>, sampling neighbouring chunks through
    /// <paramref name="map"/> so faces on chunk seams are culled correctly. Positions are world-space.
    /// </summary>
    MeshData Mesh(ChunkMap map, ChunkPos pos);
}
