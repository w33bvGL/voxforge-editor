using System.Text.Json;
using VoxForge.Core.Voxels;

namespace VoxForge.AI;

/// <summary>
/// Pulls the JSON build plan out of a model's reply. Tolerant: handles a fenced ```json block or a
/// bare top-level object, and skips ops it can't understand rather than failing the whole plan.
/// </summary>
public static class BuildPlanParser
{
    public static bool TryParse(string reply, out VoxelBuildPlan plan, out string prose)
    {
        plan = new VoxelBuildPlan("", false, []);
        prose = reply?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(reply))
            return false;

        var json = ExtractJson(reply, out prose);
        if (json is null)
            return false;

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var summary = root.TryGetProperty("summary", out var s) && s.ValueKind == JsonValueKind.String
                ? s.GetString() ?? ""
                : "";
            var clearFirst = root.TryGetProperty("clearFirst", out var c) &&
                             (c.ValueKind == JsonValueKind.True);

            var ops = new List<BuildOp>();
            if (root.TryGetProperty("ops", out var opsEl) && opsEl.ValueKind == JsonValueKind.Array)
                foreach (var op in opsEl.EnumerateArray())
                    if (TryParseOp(op, out var parsed))
                        ops.Add(parsed);

            if (ops.Count == 0 && !clearFirst)
                return false;

            plan = new VoxelBuildPlan(summary, clearFirst, ops);
            if (!string.IsNullOrWhiteSpace(summary))
                prose = string.IsNullOrWhiteSpace(prose) ? summary : prose;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryParseOp(JsonElement op, out BuildOp result)
    {
        result = default!;
        if (op.ValueKind != JsonValueKind.Object)
            return false;

        var type = op.TryGetProperty("type", out var t) ? t.GetString() : null;
        var color = ParseColor(op);

        switch (type)
        {
            case "voxel":
                result = new BuildOp(BuildOpKind.Voxel, Int(op, "x"), Int(op, "y"), Int(op, "z"), 0, 0, 0, 0, color);
                return true;
            case "box":
                result = new BuildOp(BuildOpKind.Box,
                    Int(op, "x1"), Int(op, "y1"), Int(op, "z1"),
                    Int(op, "x2"), Int(op, "y2"), Int(op, "z2"), 0, color);
                return true;
            case "sphere":
                result = new BuildOp(BuildOpKind.Sphere, Int(op, "x"), Int(op, "y"), Int(op, "z"),
                    0, 0, 0, Int(op, "r"), color);
                return true;
            default:
                return false;
        }
    }

    private static int Int(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var v))
            return 0;
        return v.ValueKind switch
        {
            JsonValueKind.Number => v.TryGetInt32(out var i) ? i : (int)Math.Round(v.GetDouble()),
            JsonValueKind.String => int.TryParse(v.GetString(), out var p) ? p : 0,
            _ => 0,
        };
    }

    private static uint ParseColor(JsonElement op)
    {
        var hex = op.TryGetProperty("color", out var c) && c.ValueKind == JsonValueKind.String
            ? c.GetString()
            : null;
        if (string.IsNullOrWhiteSpace(hex))
            return VoxelColor.Pack(0xCC, 0xCC, 0xCC);

        hex = hex.TrimStart('#');
        if (hex.Length == 6 &&
            byte.TryParse(hex.AsSpan(0, 2), System.Globalization.NumberStyles.HexNumber, null, out var r) &&
            byte.TryParse(hex.AsSpan(2, 2), System.Globalization.NumberStyles.HexNumber, null, out var g) &&
            byte.TryParse(hex.AsSpan(4, 2), System.Globalization.NumberStyles.HexNumber, null, out var b))
            return VoxelColor.Pack(r, g, b);

        return VoxelColor.Pack(0xCC, 0xCC, 0xCC);
    }

    /// <summary>Returns the JSON substring and sets <paramref name="prose"/> to the text before it.</summary>
    private static string? ExtractJson(string reply, out string prose)
    {
        prose = reply.Trim();

        // Prefer a fenced ```json ... ``` block.
        var fence = reply.IndexOf("```", StringComparison.Ordinal);
        if (fence >= 0)
        {
            var afterTag = reply.IndexOf('\n', fence);
            var close = afterTag >= 0 ? reply.IndexOf("```", afterTag, StringComparison.Ordinal) : -1;
            if (afterTag >= 0 && close > afterTag)
            {
                prose = reply[..fence].Trim();
                return reply[(afterTag + 1)..close].Trim();
            }
        }

        // Fall back to the first balanced-looking { ... } span.
        var open = reply.IndexOf('{');
        var last = reply.LastIndexOf('}');
        if (open >= 0 && last > open)
        {
            prose = reply[..open].Trim();
            return reply[open..(last + 1)];
        }

        return null;
    }
}
