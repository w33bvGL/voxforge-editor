using System.Numerics;
using VoxForge.Core.Commands;
using VoxForge.Core.Voxels;

namespace VoxForge.AI.Agent;

/// <summary>
/// The agent's sandboxed view of the voxel world. The agent never touches the <c>ChunkMap</c>
/// directly (Command Pattern): it only <em>perceives</em> (read) and <em>commands</em> (write), and
/// every command returns a <see cref="CommandResult"/> status. The implementation translates these
/// calls into geometry, accumulating all writes of one run into a single undo step via
/// <see cref="Flush"/>.
/// </summary>
public interface IWorldEnvironment
{
    BuildVolume Volume { get; }

    /// <summary>The builder's current position. <see cref="Place"/>/<see cref="Delete"/> act here.</summary>
    (int X, int Y, int Z) Cursor { get; }

    // --- Perception (read-only) ---

    VoxelProbe Probe(int x, int y, int z);

    /// <summary>Local scan around the cursor: occupied cells within <paramref name="radius"/>.</summary>
    PerceptionSnapshot Scan(int radius);

    VoxelHit Raycast(Vector3 origin, Vector3 direction, float maxDistance);

    // --- Commands (write); each validates and reports status ---

    CommandResult Move(int x, int y, int z);

    CommandResult Place(uint color, byte material = VoxelType.Materials.Solid);

    CommandResult Delete();

    CommandResult FillBox(int x1, int y1, int z1, int x2, int y2, int z2, uint color);

    CommandResult FillSphere(int cx, int cy, int cz, int radius, uint color);

    CommandResult Line(int x1, int y1, int z1, int x2, int y2, int z2, uint color);

    /// <summary>Recolor only the cells in the box that are already solid (leaves air untouched).</summary>
    CommandResult PaintRegion(int x1, int y1, int z1, int x2, int y2, int z2, uint color);

    // --- Commit boundary ---

    /// <summary>Collapse every edit made during this run into one undoable command (or null if none).</summary>
    IEditCommand? Flush(string label);

    /// <summary>Raised (throttled) after mutations so the viewport can remesh while the agent builds.</summary>
    event Action? Changed;
}
