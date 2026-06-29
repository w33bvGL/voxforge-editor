namespace VoxForge.AI.Agent;

/// <summary>The axis-aligned build volume the agent is confined to. Y is up; the floor is Y = 0.</summary>
public readonly record struct BuildVolume(int Width, int Height, int Depth)
{
    public bool Contains(int x, int y, int z) =>
        x >= 0 && y >= 0 && z >= 0 && x < Width && y < Height && z < Depth;

    public (int X, int Y, int Z) Center => (Width / 2, 0, Depth / 2);
}

/// <summary>What the agent perceives at a single cell.</summary>
public readonly record struct VoxelProbe(bool Solid, uint Color);

/// <summary>The scene's overall occupied bounds, reported once per <see cref="PerceptionSnapshot"/>.</summary>
public readonly record struct BoundsInfo(
    bool Empty,
    (int X, int Y, int Z) Min,
    (int X, int Y, int Z) Max);

/// <summary>
/// A compact local view around the cursor — <em>only</em> the occupied cells within
/// <see cref="Radius"/>, given in coordinates relative to the cursor. Empty space is never
/// enumerated, which keeps the token cost of perception proportional to what is actually there.
/// </summary>
public sealed record PerceptionSnapshot(
    (int X, int Y, int Z) Cursor,
    int Radius,
    IReadOnlyList<(int Dx, int Dy, int Dz, string Hex)> SolidCells,
    BoundsInfo SceneBounds,
    bool CursorOnGround);
