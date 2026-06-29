using VoxForge.AI.Agent;
using VoxForge.Core;
using VoxForge.Core.Commands;
using VoxForge.Core.Meshing;
using VoxForge.Core.Voxels;

namespace VoxForge.App.Editor;

/// <summary>
/// The editing brain that sits between the Core data model and the UI/viewport. It owns the
/// <see cref="ChunkMap"/>, the <see cref="HistoryStack"/> and the active mesher, and exposes a small
/// tool-facing API (ray → cell, stroke begin/paint/commit, box, flood fill, undo/redo). Keeping this
/// here — not in the view-model or the GL control — means the same operations are reusable from the
/// AI executor later and the UI layers stay thin.
/// </summary>
public sealed class VoxelWorkspace
{
    private const float MaxRayDistance = 4096f;
    private const int FloodFillCap = 1_000_000;

    private EditSession? _stroke;

    public VoxelWorkspace(int width, int height, int depth)
    {
        Width = width;
        Height = height;
        Depth = depth;
    }

    public ChunkMap Map { get; } = new();

    public HistoryStack History { get; } = new();

    public IChunkMesher Mesher { get; } = new GreedyMesher();

    public int Width { get; }

    public int Height { get; }

    public int Depth { get; }

    /// <summary>The voxel that paint/box/fill write — driven by the palette selection.</summary>
    public VoxelType ActiveVoxel { get; set; } = new(VoxelColor.Pack(0xFF, 0x7A, 0x2E), VoxelType.Materials.Solid, 200, 0);

    /// <summary>Raised after any change to the voxel data so the viewport can remesh + redraw.</summary>
    public event Action? GeometryChanged;

    /// <summary>Raised when undo/redo availability changes, for command re-evaluation.</summary>
    public event Action? HistoryChanged;

    public int VoxelCount => Map.VoxelCount;

    public bool InBounds(int x, int y, int z) =>
        x >= 0 && y >= 0 && z >= 0 && x < Width && y < Height && z < Depth;

    public VoxelHit Pick(Ray ray) => VoxelRaycast.Cast(ray.Origin, ray.Direction, MaxRayDistance, Map);

    /// <summary>Cell a paint stroke would fill: the face neighbour of a hit, else the ground plane.</summary>
    public (int X, int Y, int Z)? PlacementCell(Ray ray)
    {
        var hit = Pick(ray);
        if (hit.Hit)
        {
            if (hit.Normal == (0, 0, 0))
                return null; // ray began inside a voxel — no usable face
            var p = hit.Placement;
            return InBounds(p.X, p.Y, p.Z) ? p : null;
        }
        return GroundCell(ray);
    }

    public (int X, int Y, int Z)? EraseCell(Ray ray)
    {
        var hit = Pick(ray);
        return hit.Hit ? hit.Voxel : null;
    }

    /// <summary>The voxel the pointer is over (for the colour picker / move tool).</summary>
    public (int X, int Y, int Z)? SolidCell(Ray ray)
    {
        var hit = Pick(ray);
        return hit.Hit ? hit.Voxel : null;
    }

    /// <summary>Intersection of the ray with the build floor (y=0), clamped to the volume footprint.</summary>
    private (int X, int Y, int Z)? GroundCell(Ray ray)
    {
        if (MathF.Abs(ray.Direction.Y) < 1e-5f)
            return null;
        var t = -ray.Origin.Y / ray.Direction.Y;
        if (t < 0)
            return null;
        var p = ray.At(t);
        int x = (int)MathF.Floor(p.X), z = (int)MathF.Floor(p.Z);
        return InBounds(x, 0, z) ? (x, 0, z) : null;
    }

    // ── Brush strokes (paint / erase): many cells, one undo step ───────────────────────────────

    public void BeginStroke() => _stroke = new EditSession(Map);

    public void StrokePaint((int X, int Y, int Z) cell)
    {
        if (_stroke is null || !InBounds(cell.X, cell.Y, cell.Z))
            return;
        if (_stroke.Set(cell.X, cell.Y, cell.Z, ActiveVoxel))
            GeometryChanged?.Invoke();
    }

    public void StrokeErase((int X, int Y, int Z) cell)
    {
        if (_stroke is null || !InBounds(cell.X, cell.Y, cell.Z))
            return;
        if (_stroke.Set(cell.X, cell.Y, cell.Z, VoxelType.Air))
            GeometryChanged?.Invoke();
    }

    public void CommitStroke(string label)
    {
        var command = _stroke?.Commit(label);
        _stroke = null;
        if (command is null)
            return;
        History.Push(command);
        HistoryChanged?.Invoke();
    }

    // ── One-shot operations (box / fill): single command ───────────────────────────────────────

    public void FillBox((int X, int Y, int Z) a, (int X, int Y, int Z) b, bool erase = false)
    {
        int x0 = Math.Clamp(Math.Min(a.X, b.X), 0, Width - 1), x1 = Math.Clamp(Math.Max(a.X, b.X), 0, Width - 1);
        int y0 = Math.Clamp(Math.Min(a.Y, b.Y), 0, Height - 1), y1 = Math.Clamp(Math.Max(a.Y, b.Y), 0, Height - 1);
        int z0 = Math.Clamp(Math.Min(a.Z, b.Z), 0, Depth - 1), z1 = Math.Clamp(Math.Max(a.Z, b.Z), 0, Depth - 1);

        var value = erase ? VoxelType.Air : ActiveVoxel;
        var session = new EditSession(Map);
        for (var y = y0; y <= y1; y++)
            for (var z = z0; z <= z1; z++)
                for (var x = x0; x <= x1; x++)
                    session.Set(x, y, z, value);

        Commit(session, erase ? "Erase box" : "Box");
    }

    /// <summary>
    /// Applies an AI-generated set of coloured voxels as a single undo step. When
    /// <paramref name="clearFirst"/> is set, every existing solid voxel is cleared first so the new
    /// model replaces the old one. Each voxel keeps the <see cref="ActiveVoxel"/> material with its
    /// own colour. Returns the number of voxels written.
    /// </summary>
    public int ApplyVoxels(IEnumerable<(int X, int Y, int Z, uint Color)> voxels, bool clearFirst, string label)
    {
        var session = new EditSession(Map);

        if (clearFirst && Map.ComputeBounds() is { } bounds)
        {
            int x0 = (int)bounds.Min.X, y0 = (int)bounds.Min.Y, z0 = (int)bounds.Min.Z;
            int x1 = (int)bounds.Max.X, y1 = (int)bounds.Max.Y, z1 = (int)bounds.Max.Z;
            for (var y = y0; y <= y1; y++)
                for (var z = z0; z <= z1; z++)
                    for (var x = x0; x <= x1; x++)
                        if (InBounds(x, y, z))
                            session.Set(x, y, z, VoxelType.Air);
        }

        var written = 0;
        foreach (var (x, y, z, color) in voxels)
            if (InBounds(x, y, z) && session.Set(x, y, z, ActiveVoxel with { Color = color }))
                written++;

        Commit(session, label);
        return written;
    }

    // ── AI agent ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds a sandboxed world the AI agent perceives and commands. All map access is marshalled
    /// through <paramref name="invokeOnUi"/> (the agent loop runs off the UI thread) and live changes
    /// raise <see cref="GeometryChanged"/> so the viewport remeshes while the agent builds. Call
    /// <see cref="CommitAgentBuild"/> when the run finishes to land it as a single undo step.
    /// </summary>
    public IWorldEnvironment CreateAgentEnvironment(Action<Action> invokeOnUi)
    {
        var env = new VoxelWorldEnvironment(Map, new BuildVolume(Width, Height, Depth), invokeOnUi);
        env.Changed += () => GeometryChanged?.Invoke();
        return env;
    }

    /// <summary>Collapses the agent run's accumulated edits into one undoable history entry.</summary>
    public int CommitAgentBuild(IWorldEnvironment env, string label)
    {
        var command = env.Flush(label);
        if (command is null)
            return 0;
        History.Push(command);
        GeometryChanged?.Invoke();
        HistoryChanged?.Invoke();
        return command.AffectedVoxels;
    }

    /// <summary>Flood-fills the connected region of the start cell's type (DESIGN.md → FillTool, BFS-capped).</summary>
    public void FloodFill((int X, int Y, int Z) start)
    {
        if (!InBounds(start.X, start.Y, start.Z))
            return;
        var target = Map.GetVoxel(start.X, start.Y, start.Z);
        if (target == ActiveVoxel)
            return;

        var session = new EditSession(Map);
        var queue = new Queue<(int X, int Y, int Z)>();
        var seen = new HashSet<(int, int, int)> { start };
        queue.Enqueue(start);

        while (queue.Count > 0 && session.Count < FloodFillCap)
        {
            var (x, y, z) = queue.Dequeue();
            if (Map.GetVoxel(x, y, z) != target)
                continue;
            session.Set(x, y, z, ActiveVoxel);

            foreach (var (nx, ny, nz) in Neighbours(x, y, z))
            {
                if (InBounds(nx, ny, nz) && seen.Add((nx, ny, nz)) && Map.GetVoxel(nx, ny, nz) == target)
                    queue.Enqueue((nx, ny, nz));
            }
        }

        Commit(session, "Fill");
    }

    private static IEnumerable<(int, int, int)> Neighbours(int x, int y, int z)
    {
        yield return (x + 1, y, z);
        yield return (x - 1, y, z);
        yield return (x, y + 1, z);
        yield return (x, y - 1, z);
        yield return (x, y, z + 1);
        yield return (x, y, z - 1);
    }

    private void Commit(EditSession session, string label)
    {
        var command = session.Commit(label);
        if (command is null)
            return;
        History.Push(command);
        GeometryChanged?.Invoke();
        HistoryChanged?.Invoke();
    }

    // ── History ────────────────────────────────────────────────────────────────────────────────

    public bool CanUndo => History.CanUndo;

    public bool CanRedo => History.CanRedo;

    public void Undo()
    {
        if (!History.CanUndo)
            return;
        History.Undo(Map);
        GeometryChanged?.Invoke();
        HistoryChanged?.Invoke();
    }

    public void Redo()
    {
        if (!History.CanRedo)
            return;
        History.Redo(Map);
        GeometryChanged?.Invoke();
        HistoryChanged?.Invoke();
    }

    /// <summary>Tight bounds of solid voxels, defaulting to the build volume when empty.</summary>
    public (System.Numerics.Vector3 Min, System.Numerics.Vector3 Max) FramingBounds()
    {
        var bounds = Map.ComputeBounds();
        return bounds ?? (System.Numerics.Vector3.Zero, new System.Numerics.Vector3(Width, Height, Depth));
    }
}
