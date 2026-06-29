using System.Diagnostics;
using System.Numerics;
using VoxForge.Core.Commands;
using VoxForge.Core.Voxels;

namespace VoxForge.AI.Agent;

/// <summary>
/// The concrete bridge between the agent and the live <see cref="ChunkMap"/>. Every write is routed
/// through one <see cref="EditSession"/> so the whole run collapses to a single undo step at
/// <see cref="Flush"/>. The map is single-threaded (the renderer reads it on the UI thread), so all
/// map access is marshalled through <paramref name="invokeOnUi"/> — a synchronous "run on the UI
/// thread and wait" delegate. In tests it is left null and runs inline.
/// </summary>
public sealed class VoxelWorldEnvironment : IWorldEnvironment
{
    private const double ThrottleMs = 33; // ~30 Hz live remesh while building

    private readonly ChunkMap _map;
    private readonly EditSession _session;
    private readonly Action<Action>? _invokeOnUi;
    private readonly byte _roughness;
    private readonly byte _metallic;
    private readonly Stopwatch _sinceChanged = Stopwatch.StartNew();

    private (int X, int Y, int Z) _cursor;

    public VoxelWorldEnvironment(
        ChunkMap map,
        BuildVolume volume,
        Action<Action>? invokeOnUi = null,
        byte roughness = 200,
        byte metallic = 0)
    {
        _map = map;
        Volume = volume;
        _invokeOnUi = invokeOnUi;
        _roughness = roughness;
        _metallic = metallic;
        _session = new EditSession(map);
        _cursor = volume.Center;
    }

    public BuildVolume Volume { get; }

    public (int X, int Y, int Z) Cursor => _cursor;

    public event Action? Changed;

    // --- Perception -------------------------------------------------------

    public VoxelProbe Probe(int x, int y, int z) => OnUi(() =>
    {
        var v = _map.GetVoxel(x, y, z);
        return new VoxelProbe(!v.IsAir, v.Color);
    });

    public PerceptionSnapshot Scan(int radius) => OnUi(() =>
    {
        radius = Math.Clamp(radius, 1, 24);
        var (cx, cy, cz) = _cursor;
        var cells = new List<(int, int, int, string)>();
        for (var dy = -radius; dy <= radius; dy++)
            for (var dz = -radius; dz <= radius; dz++)
                for (var dx = -radius; dx <= radius; dx++)
                {
                    var v = _map.GetVoxel(cx + dx, cy + dy, cz + dz);
                    if (!v.IsAir)
                        cells.Add((dx, dy, dz, ToHex(v.Color)));
                }

        return new PerceptionSnapshot(_cursor, radius, cells, ReadBounds(), cy == 0);
    });

    public VoxelHit Raycast(Vector3 origin, Vector3 direction, float maxDistance) =>
        OnUi(() => VoxelRaycast.Cast(origin, direction, maxDistance, _map));

    // --- Commands ---------------------------------------------------------

    public CommandResult Move(int x, int y, int z)
    {
        if (!Volume.Contains(x, y, z))
            return OutOfBounds(x, y, z);
        _cursor = (x, y, z);
        return CommandResult.Done($"cursor at ({x},{y},{z})");
    }

    public CommandResult Place(uint color, byte material = VoxelType.Materials.Solid) => OnUi(() =>
    {
        var (x, y, z) = _cursor;
        if (!Volume.Contains(x, y, z))
            return OutOfBounds(x, y, z);
        if (_map.IsSolid(x, y, z))
            return CommandResult.Fail(
                $"cell ({x},{y},{z}) already occupied by {ToHex(_map.GetVoxel(x, y, z).Color)}; move or delete_block first");

        var changed = _session.Set(x, y, z, new VoxelType(color, material, _roughness, _metallic));
        RaiseChanged();
        return CommandResult.Done($"placed {ToHex(color)} at ({x},{y},{z})", changed ? 1 : 0);
    });

    public CommandResult Delete() => OnUi(() =>
    {
        var (x, y, z) = _cursor;
        if (!_map.IsSolid(x, y, z))
            return CommandResult.Fail($"cell ({x},{y},{z}) is already empty");
        _session.Set(x, y, z, VoxelType.Air);
        RaiseChanged();
        return CommandResult.Done($"deleted voxel at ({x},{y},{z})", 1);
    });

    public CommandResult FillBox(int x1, int y1, int z1, int x2, int y2, int z2, uint color) => OnUi(() =>
    {
        int ax = Math.Min(x1, x2), bx = Math.Max(x1, x2);
        int ay = Math.Min(y1, y2), by = Math.Max(y1, y2);
        int az = Math.Min(z1, z2), bz = Math.Max(z1, z2);
        var type = new VoxelType(color, VoxelType.Materials.Solid, _roughness, _metallic);

        var written = 0;
        var clipped = false;
        for (var y = ay; y <= by; y++)
            for (var z = az; z <= bz; z++)
                for (var x = ax; x <= bx; x++)
                {
                    if (!Volume.Contains(x, y, z)) { clipped = true; continue; }
                    if (_session.Set(x, y, z, type)) written++;
                }

        return FillReport("fill_box", written, clipped);
    });

    public CommandResult FillSphere(int cx, int cy, int cz, int radius, uint color) => OnUi(() =>
    {
        radius = Math.Max(0, radius);
        var r2 = (radius + 0.5) * (radius + 0.5);
        var type = new VoxelType(color, VoxelType.Materials.Solid, _roughness, _metallic);

        var written = 0;
        var clipped = false;
        for (var dy = -radius; dy <= radius; dy++)
            for (var dz = -radius; dz <= radius; dz++)
                for (var dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy + dz * dz > r2) continue;
                    int x = cx + dx, y = cy + dy, z = cz + dz;
                    if (!Volume.Contains(x, y, z)) { clipped = true; continue; }
                    if (_session.Set(x, y, z, type)) written++;
                }

        return FillReport("fill_sphere", written, clipped);
    });

    public CommandResult Line(int x1, int y1, int z1, int x2, int y2, int z2, uint color) => OnUi(() =>
    {
        var type = new VoxelType(color, VoxelType.Materials.Solid, _roughness, _metallic);
        var written = 0;
        var clipped = false;
        foreach (var (x, y, z) in Bresenham3D(x1, y1, z1, x2, y2, z2))
        {
            if (!Volume.Contains(x, y, z)) { clipped = true; continue; }
            if (_session.Set(x, y, z, type)) written++;
        }

        return FillReport("line", written, clipped);
    });

    public CommandResult PaintRegion(int x1, int y1, int z1, int x2, int y2, int z2, uint color) => OnUi(() =>
    {
        int ax = Math.Min(x1, x2), bx = Math.Max(x1, x2);
        int ay = Math.Min(y1, y2), by = Math.Max(y1, y2);
        int az = Math.Min(z1, z2), bz = Math.Max(z1, z2);

        var painted = 0;
        for (var y = ay; y <= by; y++)
            for (var z = az; z <= bz; z++)
                for (var x = ax; x <= bx; x++)
                {
                    if (!Volume.Contains(x, y, z)) continue;
                    var current = _map.GetVoxel(x, y, z);
                    if (current.IsAir) continue; // recolor solid cells only
                    if (_session.Set(x, y, z, current with { Color = color })) painted++;
                }

        if (painted == 0)
            return CommandResult.Fail("paint_region affected nothing — the box contains no solid voxels");
        RaiseChanged();
        return CommandResult.Done($"recolored {painted} voxel(s) to {ToHex(color)}", painted);
    });

    public IEditCommand? Flush(string label) => OnUi(() =>
    {
        var command = _session.Commit(label);
        RaiseChanged(force: true);
        return command;
    });

    // --- Helpers ----------------------------------------------------------

    private CommandResult FillReport(string op, int written, bool clipped)
    {
        if (written == 0)
            return clipped
                ? CommandResult.Fail($"{op} wrote nothing — the whole shape was outside the build volume")
                : CommandResult.Done($"{op} changed no cells (already filled with that color)");
        RaiseChanged();
        var note = clipped ? " (part of the shape was outside the volume and was clipped)" : "";
        return CommandResult.Done($"{op} wrote {written} voxel(s){note}", written);
    }

    private static CommandResult OutOfBounds(int x, int y, int z) =>
        CommandResult.Fail($"({x},{y},{z}) is outside the build volume");

    private BoundsInfo ReadBounds()
    {
        var b = _map.ComputeBounds();
        if (b is null)
            return new BoundsInfo(true, default, default);
        var (mn, mx) = b.Value;
        // ComputeBounds returns an exclusive max; report inclusive cell coords.
        return new BoundsInfo(false,
            ((int)mn.X, (int)mn.Y, (int)mn.Z),
            ((int)mx.X - 1, (int)mx.Y - 1, (int)mx.Z - 1));
    }

    private void RaiseChanged(bool force = false)
    {
        if (Changed is null)
            return;
        if (!force && _sinceChanged.Elapsed.TotalMilliseconds < ThrottleMs)
            return;
        _sinceChanged.Restart();
        Changed.Invoke();
    }

    private void OnUi(Action action)
    {
        if (_invokeOnUi is null) action();
        else _invokeOnUi(action);
    }

    private T OnUi<T>(Func<T> func)
    {
        if (_invokeOnUi is null)
            return func();
        T result = default!;
        _invokeOnUi(() => result = func());
        return result;
    }

    private static string ToHex(uint packed)
    {
        var (r, g, b, _) = VoxelColor.Unpack(packed);
        return $"#{r:X2}{g:X2}{b:X2}";
    }

    /// <summary>3D Bresenham — yields every cell on the line between the two inclusive endpoints.</summary>
    private static IEnumerable<(int X, int Y, int Z)> Bresenham3D(int x1, int y1, int z1, int x2, int y2, int z2)
    {
        int dx = Math.Abs(x2 - x1), dy = Math.Abs(y2 - y1), dz = Math.Abs(z2 - z1);
        int sx = x1 < x2 ? 1 : -1, sy = y1 < y2 ? 1 : -1, sz = z1 < z2 ? 1 : -1;
        int x = x1, y = y1, z = z1;

        if (dx >= dy && dx >= dz)
        {
            int ey = 2 * dy - dx, ez = 2 * dz - dx;
            for (var i = 0; i <= dx; i++)
            {
                yield return (x, y, z);
                if (ey >= 0) { y += sy; ey -= 2 * dx; }
                if (ez >= 0) { z += sz; ez -= 2 * dx; }
                ey += 2 * dy; ez += 2 * dz; x += sx;
            }
        }
        else if (dy >= dx && dy >= dz)
        {
            int ex = 2 * dx - dy, ez = 2 * dz - dy;
            for (var i = 0; i <= dy; i++)
            {
                yield return (x, y, z);
                if (ex >= 0) { x += sx; ex -= 2 * dy; }
                if (ez >= 0) { z += sz; ez -= 2 * dy; }
                ex += 2 * dx; ez += 2 * dz; y += sy;
            }
        }
        else
        {
            int ex = 2 * dx - dz, ey = 2 * dy - dz;
            for (var i = 0; i <= dz; i++)
            {
                yield return (x, y, z);
                if (ex >= 0) { x += sx; ex -= 2 * dz; }
                if (ey >= 0) { y += sy; ey -= 2 * dz; }
                ex += 2 * dx; ey += 2 * dy; z += sz;
            }
        }
    }
}
