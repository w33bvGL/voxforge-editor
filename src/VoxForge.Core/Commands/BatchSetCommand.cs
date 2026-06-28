using VoxForge.Core.Voxels;

namespace VoxForge.Core.Commands;

/// <summary>
/// A bulk edit — box fill, flood fill, paste, an AI operation, or a single brush stroke that
/// touched many cells. Stored as a sparse delta array so "fill 100×100" costs ~20 bytes/voxel.
/// </summary>
public sealed class BatchSetCommand(IReadOnlyList<VoxelEdit> edits, string label) : IEditCommand
{
    public string Label { get; } = label;

    public int AffectedVoxels => edits.Count;

    public void Do(ChunkMap map)
    {
        foreach (var e in edits)
            map.SetVoxel(e.X, e.Y, e.Z, e.After);
    }

    public void Undo(ChunkMap map)
    {
        // Cells are independent, so reverse order isn't required for correctness.
        foreach (var e in edits)
            map.SetVoxel(e.X, e.Y, e.Z, e.Before);
    }
}
