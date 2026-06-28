using System.Numerics;

namespace VoxForge.Core.Voxels;

/// <summary>Result of casting a ray into the voxel grid.</summary>
/// <param name="Hit">Whether a solid voxel was struck within range.</param>
/// <param name="Voxel">The struck voxel's integer coordinate (valid only when <paramref name="Hit"/>).</param>
/// <param name="Normal">
/// Unit face normal of the struck face. <see cref="Placement"/> = <paramref name="Voxel"/> + this,
/// i.e. the empty cell a "paint" tool would fill. Zero when the ray started inside a solid voxel.
/// </param>
/// <param name="Distance">Ray parameter (in world units) at the point of contact.</param>
public readonly record struct VoxelHit(bool Hit, (int X, int Y, int Z) Voxel, (int X, int Y, int Z) Normal, float Distance)
{
    public static VoxelHit Miss => default;

    public (int X, int Y, int Z) Placement =>
        (Voxel.X + Normal.X, Voxel.Y + Normal.Y, Voxel.Z + Normal.Z);
}

/// <summary>
/// Amanatides &amp; Woo voxel traversal (DESIGN.md → "Ray casting / DDA"): walks the exact set of
/// grid cells a ray passes through in O(cells), reporting the first solid hit and the face entered.
/// Used by every pointer-driven tool to turn a screen ray into a voxel coordinate.
/// </summary>
public static class VoxelRaycast
{
    public static VoxelHit Cast(Vector3 origin, Vector3 direction, float maxDistance, ChunkMap map) =>
        Cast(origin, direction, maxDistance, map.IsSolid);

    public static VoxelHit Cast(Vector3 origin, Vector3 direction, float maxDistance, Func<int, int, int, bool> isSolid)
    {
        var len = direction.Length();
        if (len < 1e-6f)
            return VoxelHit.Miss;
        direction /= len;

        int x = (int)MathF.Floor(origin.X), y = (int)MathF.Floor(origin.Y), z = (int)MathF.Floor(origin.Z);

        // Origin already inside geometry: report it with no usable face normal.
        if (isSolid(x, y, z))
            return new VoxelHit(true, (x, y, z), (0, 0, 0), 0f);

        int stepX = Sign(direction.X), stepY = Sign(direction.Y), stepZ = Sign(direction.Z);
        var tDelta = new Vector3(
            direction.X != 0 ? MathF.Abs(1f / direction.X) : float.PositiveInfinity,
            direction.Y != 0 ? MathF.Abs(1f / direction.Y) : float.PositiveInfinity,
            direction.Z != 0 ? MathF.Abs(1f / direction.Z) : float.PositiveInfinity);
        var tMax = new Vector3(
            BoundaryT(origin.X, direction.X, x, stepX, tDelta.X),
            BoundaryT(origin.Y, direction.Y, y, stepY, tDelta.Y),
            BoundaryT(origin.Z, direction.Z, z, stepZ, tDelta.Z));

        while (true)
        {
            // Advance across the nearest cell boundary; the axis we cross gives the entry face.
            int nx = 0, ny = 0, nz = 0;
            float t;
            if (tMax.X <= tMax.Y && tMax.X <= tMax.Z)
            {
                x += stepX; t = tMax.X; tMax.X += tDelta.X; nx = -stepX;
            }
            else if (tMax.Y <= tMax.Z)
            {
                y += stepY; t = tMax.Y; tMax.Y += tDelta.Y; ny = -stepY;
            }
            else
            {
                z += stepZ; t = tMax.Z; tMax.Z += tDelta.Z; nz = -stepZ;
            }

            if (t > maxDistance)
                return VoxelHit.Miss;

            if (isSolid(x, y, z))
                return new VoxelHit(true, (x, y, z), (nx, ny, nz), t);
        }
    }

    private static int Sign(float v) => v > 0 ? 1 : v < 0 ? -1 : 0;

    private static float BoundaryT(float origin, float dir, int cell, int step, float tDelta)
    {
        if (step == 0)
            return float.PositiveInfinity;
        var boundary = step > 0 ? cell + 1 : cell;
        return (boundary - origin) / dir;
    }
}
