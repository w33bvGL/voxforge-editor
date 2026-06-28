using VoxForge.Core.Voxels;

namespace VoxForge.Core.Commands;

/// <summary>
/// A reversible edit, stored as a delta rather than a snapshot (DESIGN.md → "Command Pattern +
/// Delta Encoding"). Memory cost is proportional to the cells touched, not the scene size.
/// </summary>
public interface IEditCommand
{
    /// <summary>Short, human-readable name for the history UI ("Paint", "Fill box", …).</summary>
    string Label { get; }

    /// <summary>Number of voxels this command writes — used for history memory budgeting.</summary>
    int AffectedVoxels { get; }

    void Do(ChunkMap map);

    void Undo(ChunkMap map);
}
