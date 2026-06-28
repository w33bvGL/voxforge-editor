using VoxForge.Core.Voxels;

namespace VoxForge.Core.Commands;

/// <summary>
/// Accumulates edits while applying them to the map live, so a brush stroke is responsive yet ends
/// up as a <em>single</em> undo step. The tool calls <see cref="Set"/> as the pointer drags, then
/// <see cref="Commit"/> on release to get one command to push onto the history.
/// </summary>
/// <remarks>
/// Per-cell the original "before" value is kept even if the same cell is painted repeatedly during
/// the stroke, and net-zero edits (painted then erased back) are dropped at commit time.
/// </remarks>
public sealed class EditSession(ChunkMap map)
{
    private readonly Dictionary<(int, int, int), VoxelEdit> _edits = [];

    public int Count => _edits.Count;

    /// <summary>Applies a voxel write immediately and records it. Returns true if the cell changed.</summary>
    public bool Set(int x, int y, int z, VoxelType type)
    {
        var key = (x, y, z);
        var before = map.SetVoxel(x, y, z, type);
        if (before == type && !_edits.ContainsKey(key))
            return false; // genuine no-op

        _edits[key] = _edits.TryGetValue(key, out var existing)
            ? existing with { After = type }     // keep the stroke's original Before
            : new VoxelEdit(x, y, z, before, type);
        return true;
    }

    /// <summary>Builds an undoable command from the recorded edits, or null if nothing net-changed.</summary>
    public IEditCommand? Commit(string label)
    {
        var changes = new List<VoxelEdit>(_edits.Count);
        foreach (var e in _edits.Values)
            if (e.Before != e.After)
                changes.Add(e);

        return changes.Count switch
        {
            0 => null,
            1 => new SetVoxelCommand(changes[0], label),
            _ => new BatchSetCommand(changes, label),
        };
    }
}
