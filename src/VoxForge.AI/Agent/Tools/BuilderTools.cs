using System.Numerics;
using System.Text;
using System.Text.Json;

namespace VoxForge.AI.Agent.Tools;

/// <summary>Local perception. Returns only the occupied cells within the radius, relative to the
/// cursor — the agent's eyes on the world.</summary>
public sealed class ScanTool : AgentTool
{
    public override string Name => "scan_environment";
    protected override string Description =>
        "Look at the voxels around your cursor. Returns only OCCUPIED cells within 'radius', " +
        "as offsets (dx,dy,dz) relative to the cursor, with their colors. Call this before " +
        "building in an unknown spot or editing existing geometry — do not guess what is there.";

    protected override string InputSchemaJson => """
        {
          "type": "object",
          "properties": {
            "radius": { "type": "integer", "description": "Half-size of the cube to scan (1-24). Default 6." }
          }
        }
        """;

    private const int MaxListed = 300;

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world)
    {
        var snap = world.Scan(IntOr(input, "radius", 6));
        var sb = new StringBuilder();
        var (cx, cy, cz) = snap.Cursor;
        sb.Append($"cursor at ({cx},{cy},{cz}), {(snap.CursorOnGround ? "on the ground (Y=0)" : "above the ground")}. ");
        sb.Append(snap.SceneBounds.Empty
            ? "scene is empty. "
            : $"scene occupies ({snap.SceneBounds.Min.X},{snap.SceneBounds.Min.Y},{snap.SceneBounds.Min.Z})..({snap.SceneBounds.Max.X},{snap.SceneBounds.Max.Y},{snap.SceneBounds.Max.Z}). ");

        if (snap.SolidCells.Count == 0)
        {
            sb.Append($"no solid voxels within radius {snap.Radius} of the cursor.");
            return CommandResult.Done(sb.ToString());
        }

        sb.Append($"{snap.SolidCells.Count} solid cell(s) within radius {snap.Radius} (offsets from cursor): ");
        var n = Math.Min(snap.SolidCells.Count, MaxListed);
        for (var i = 0; i < n; i++)
        {
            var c = snap.SolidCells[i];
            sb.Append($"[{c.Dx},{c.Dy},{c.Dz} {c.Hex}]");
            if (i < n - 1) sb.Append(' ');
        }
        if (snap.SolidCells.Count > MaxListed)
            sb.Append($" …(+{snap.SolidCells.Count - MaxListed} more — use a smaller radius)");

        return CommandResult.Done(sb.ToString());
    }
}

/// <summary>Cast a ray and report the first solid hit, its face normal, and the empty cell in front.</summary>
public sealed class RaycastTool : AgentTool
{
    public override string Name => "raycast";
    protected override string Description =>
        "Cast a ray through the world and report the first solid voxel it hits, the face normal, " +
        "and the empty cell just in front of that face (where a block would attach).";

    protected override string InputSchemaJson => """
        {
          "type": "object",
          "properties": {
            "origin": { "type": "array", "items": { "type": "number" }, "minItems": 3, "maxItems": 3 },
            "direction": { "type": "array", "items": { "type": "number" }, "minItems": 3, "maxItems": 3 },
            "maxDistance": { "type": "number", "description": "Max ray length in voxels. Default 128." }
          },
          "required": ["origin", "direction"]
        }
        """;

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world)
    {
        if (!TryVec3(input, "origin", out var ox, out var oy, out var oz))
            return CommandResult.Fail("'origin' must be a [x,y,z] array");
        if (!TryVec3(input, "direction", out var dx, out var dy, out var dz))
            return CommandResult.Fail("'direction' must be a [x,y,z] array");

        var maxDist = input.TryGetProperty("maxDistance", out var md) && md.ValueKind == JsonValueKind.Number
            ? (float)md.GetDouble()
            : 128f;

        var hit = world.Raycast(new Vector3(ox, oy, oz), new Vector3(dx, dy, dz), maxDist);
        if (!hit.Hit)
            return CommandResult.Done("ray hit nothing within range");

        var p = hit.Placement;
        return CommandResult.Done(
            $"hit voxel ({hit.Voxel.X},{hit.Voxel.Y},{hit.Voxel.Z}), normal ({hit.Normal.X},{hit.Normal.Y},{hit.Normal.Z}), " +
            $"empty cell in front ({p.X},{p.Y},{p.Z}), distance {hit.Distance:0.0}");
    }
}

/// <summary>Reposition the cursor.</summary>
public sealed class MoveTool : AgentTool
{
    public override string Name => "move";
    protected override string Description =>
        "Move your build cursor to (x,y,z). place_block and delete_block act at the cursor.";

    protected override string InputSchemaJson => """
        {
          "type": "object",
          "properties": {
            "x": { "type": "integer" }, "y": { "type": "integer" }, "z": { "type": "integer" }
          },
          "required": ["x", "y", "z"]
        }
        """;

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world) =>
        TryInt(input, "x", out var x) && TryInt(input, "y", out var y) && TryInt(input, "z", out var z)
            ? world.Move(x, y, z)
            : Missing("x", "y", "z");
}

/// <summary>Place one voxel at the cursor.</summary>
public sealed class PlaceBlockTool : AgentTool
{
    public override string Name => "place_block";
    protected override string Description =>
        "Place a single voxel of the given color at the cursor. Fails if the cell is occupied.";

    protected override string InputSchemaJson => """
        {
          "type": "object",
          "properties": {
            "color": { "type": "string", "description": "#RRGGBB hex color" }
          },
          "required": ["color"]
        }
        """;

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world) =>
        TryColor(input, "color", out var c) ? world.Place(c) : MissingColor();
}

/// <summary>Delete the voxel at the cursor.</summary>
public sealed class DeleteBlockTool : AgentTool
{
    public override string Name => "delete_block";
    protected override string Description => "Delete the voxel at the cursor. Fails if the cell is empty.";
    protected override string InputSchemaJson => """{ "type": "object", "properties": {} }""";

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world) => world.Delete();
}

/// <summary>Fill a solid axis-aligned box.</summary>
public sealed class FillBoxTool : AgentTool
{
    public override string Name => "fill_box";
    protected override string Description =>
        "Fill a SOLID axis-aligned box between two inclusive corners with one color. Use this for " +
        "bulk volume (walls, slabs, bodies) instead of placing single blocks.";

    protected override string InputSchemaJson => """
        {
          "type": "object",
          "properties": {
            "x1": { "type": "integer" }, "y1": { "type": "integer" }, "z1": { "type": "integer" },
            "x2": { "type": "integer" }, "y2": { "type": "integer" }, "z2": { "type": "integer" },
            "color": { "type": "string", "description": "#RRGGBB hex color" }
          },
          "required": ["x1","y1","z1","x2","y2","z2","color"]
        }
        """;

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world)
    {
        if (!TryColor(input, "color", out var c)) return MissingColor();
        if (!TryInt(input, "x1", out var x1) || !TryInt(input, "y1", out var y1) || !TryInt(input, "z1", out var z1) ||
            !TryInt(input, "x2", out var x2) || !TryInt(input, "y2", out var y2) || !TryInt(input, "z2", out var z2))
            return Missing("x1", "y1", "z1", "x2", "y2", "z2");
        return world.FillBox(x1, y1, z1, x2, y2, z2, c);
    }
}

/// <summary>Fill a solid sphere.</summary>
public sealed class FillSphereTool : AgentTool
{
    public override string Name => "fill_sphere";
    protected override string Description =>
        "Fill a SOLID sphere of integer radius centered at (x,y,z). Great for heads, fruit, foliage.";

    protected override string InputSchemaJson => """
        {
          "type": "object",
          "properties": {
            "x": { "type": "integer" }, "y": { "type": "integer" }, "z": { "type": "integer" },
            "r": { "type": "integer", "description": "radius in voxels" },
            "color": { "type": "string", "description": "#RRGGBB hex color" }
          },
          "required": ["x","y","z","r","color"]
        }
        """;

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world)
    {
        if (!TryColor(input, "color", out var c)) return MissingColor();
        if (!TryInt(input, "x", out var x) || !TryInt(input, "y", out var y) || !TryInt(input, "z", out var z) ||
            !TryInt(input, "r", out var r))
            return Missing("x", "y", "z", "r");
        return world.FillSphere(x, y, z, r, c);
    }
}

/// <summary>Draw a voxel line between two points.</summary>
public sealed class LineTool : AgentTool
{
    public override string Name => "line";
    protected override string Description =>
        "Draw a 1-voxel-thick line between two inclusive endpoints. Good for stems, wires, edges.";

    protected override string InputSchemaJson => """
        {
          "type": "object",
          "properties": {
            "x1": { "type": "integer" }, "y1": { "type": "integer" }, "z1": { "type": "integer" },
            "x2": { "type": "integer" }, "y2": { "type": "integer" }, "z2": { "type": "integer" },
            "color": { "type": "string", "description": "#RRGGBB hex color" }
          },
          "required": ["x1","y1","z1","x2","y2","z2","color"]
        }
        """;

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world)
    {
        if (!TryColor(input, "color", out var c)) return MissingColor();
        if (!TryInt(input, "x1", out var x1) || !TryInt(input, "y1", out var y1) || !TryInt(input, "z1", out var z1) ||
            !TryInt(input, "x2", out var x2) || !TryInt(input, "y2", out var y2) || !TryInt(input, "z2", out var z2))
            return Missing("x1", "y1", "z1", "x2", "y2", "z2");
        return world.Line(x1, y1, z1, x2, y2, z2, c);
    }
}

/// <summary>Recolor existing solid voxels inside a box.</summary>
public sealed class PaintRegionTool : AgentTool
{
    public override string Name => "paint_region";
    protected override string Description =>
        "Recolor ONLY the solid voxels inside a box to a new color (air cells are left empty). " +
        "Use this to recolor part of an existing model without adding geometry.";

    protected override string InputSchemaJson => """
        {
          "type": "object",
          "properties": {
            "x1": { "type": "integer" }, "y1": { "type": "integer" }, "z1": { "type": "integer" },
            "x2": { "type": "integer" }, "y2": { "type": "integer" }, "z2": { "type": "integer" },
            "color": { "type": "string", "description": "#RRGGBB hex color" }
          },
          "required": ["x1","y1","z1","x2","y2","z2","color"]
        }
        """;

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world)
    {
        if (!TryColor(input, "color", out var c)) return MissingColor();
        if (!TryInt(input, "x1", out var x1) || !TryInt(input, "y1", out var y1) || !TryInt(input, "z1", out var z1) ||
            !TryInt(input, "x2", out var x2) || !TryInt(input, "y2", out var y2) || !TryInt(input, "z2", out var z2))
            return Missing("x1", "y1", "z1", "x2", "y2", "z2");
        return world.PaintRegion(x1, y1, z1, x2, y2, z2, c);
    }
}

/// <summary>Signals the build is complete. The runner stops the loop when this is called.</summary>
public sealed class FinishTool : AgentTool
{
    public const string ToolName = "finish";

    public override string Name => ToolName;
    protected override string Description =>
        "Call this when the model is complete. Provide a one-sentence summary of what you built. " +
        "Do not call any tools after finish.";

    protected override string InputSchemaJson => """
        {
          "type": "object",
          "properties": {
            "summary": { "type": "string", "description": "Short summary of the finished build" }
          },
          "required": ["summary"]
        }
        """;

    public override CommandResult Invoke(JsonElement input, IWorldEnvironment world)
    {
        var summary = input.ValueKind == JsonValueKind.Object &&
                      input.TryGetProperty("summary", out var s) && s.ValueKind == JsonValueKind.String
            ? s.GetString() ?? ""
            : "";
        return CommandResult.Done(summary);
    }
}
