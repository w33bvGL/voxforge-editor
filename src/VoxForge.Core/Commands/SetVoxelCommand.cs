using VoxForge.Core.Voxels;

namespace VoxForge.Core.Commands;

/// <summary>The single-voxel edit — what the Paint and Eraser tools emit per click.</summary>
public sealed class SetVoxelCommand(VoxelEdit edit, string label = "Paint") : IEditCommand
{
    public string Label { get; } = label;

    public int AffectedVoxels => 1;

    public void Do(ChunkMap map) => map.SetVoxel(edit.X, edit.Y, edit.Z, edit.After);

    public void Undo(ChunkMap map) => map.SetVoxel(edit.X, edit.Y, edit.Z, edit.Before);
}
