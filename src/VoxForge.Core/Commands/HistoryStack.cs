using VoxForge.Core.Voxels;

namespace VoxForge.Core.Commands;

/// <summary>
/// Bounded undo/redo history (DESIGN.md → "History stack"). Holds command deltas, not snapshots,
/// and evicts the oldest entry past <see cref="Capacity"/> so memory stays bounded on long sessions.
/// </summary>
public sealed class HistoryStack(int capacity = 200)
{
    private readonly List<IEditCommand> _undo = [];
    private readonly List<IEditCommand> _redo = [];

    public int Capacity { get; } = capacity;

    /// <summary>Raised after any operation that changes what undo/redo would do.</summary>
    public event Action? Changed;

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    public string? UndoLabel => CanUndo ? _undo[^1].Label : null;

    public string? RedoLabel => CanRedo ? _redo[^1].Label : null;

    /// <summary>Records a command whose effect is already applied to the map (e.g. a live stroke).</summary>
    public void Push(IEditCommand command)
    {
        _undo.Add(command);
        if (_undo.Count > Capacity)
            _undo.RemoveAt(0);
        _redo.Clear();
        Changed?.Invoke();
    }

    /// <summary>Applies a command to the map and records it.</summary>
    public void Execute(IEditCommand command, ChunkMap map)
    {
        command.Do(map);
        Push(command);
    }

    public void Undo(ChunkMap map)
    {
        if (!CanUndo)
            return;
        var command = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        command.Undo(map);
        _redo.Add(command);
        Changed?.Invoke();
    }

    public void Redo(ChunkMap map)
    {
        if (!CanRedo)
            return;
        var command = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        command.Do(map);
        _undo.Add(command);
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (_undo.Count == 0 && _redo.Count == 0)
            return;
        _undo.Clear();
        _redo.Clear();
        Changed?.Invoke();
    }
}
