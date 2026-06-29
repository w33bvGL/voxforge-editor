using System.Globalization;
using System.Text.Json;

namespace VoxForge.AI.Agent.Tools;

/// <summary>Base for the builder tools: caches the schema and centralises argument parsing so a
/// malformed argument becomes a clean <see cref="CommandResult.Fail"/> (fed back to the model)
/// rather than an exception.</summary>
public abstract class AgentTool : IAgentTool
{
    private ToolSchema? _schema;

    public abstract string Name { get; }

    protected abstract string Description { get; }

    /// <summary>The JSON-Schema object describing this tool's input (properties + required).</summary>
    protected abstract string InputSchemaJson { get; }

    public ToolSchema Schema => _schema ??= new ToolSchema(
        Name, Description, JsonDocument.Parse(InputSchemaJson).RootElement.Clone());

    public abstract CommandResult Invoke(JsonElement input, IWorldEnvironment world);

    // --- Argument helpers -------------------------------------------------

    protected static bool TryInt(JsonElement input, string name, out int value)
    {
        value = 0;
        if (input.ValueKind != JsonValueKind.Object || !input.TryGetProperty(name, out var v))
            return false;
        switch (v.ValueKind)
        {
            case JsonValueKind.Number:
                value = v.TryGetInt32(out var i) ? i : (int)Math.Round(v.GetDouble());
                return true;
            case JsonValueKind.String:
                return int.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
            default:
                return false;
        }
    }

    protected static int IntOr(JsonElement input, string name, int fallback) =>
        TryInt(input, name, out var v) ? v : fallback;

    /// <summary>Parse a <c>#RRGGBB</c> (or bare <c>RRGGBB</c>) color. Returns false when absent/invalid.</summary>
    protected static bool TryColor(JsonElement input, string name, out uint packed)
    {
        packed = 0;
        if (input.ValueKind != JsonValueKind.Object ||
            !input.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.String)
            return false;

        var hex = v.GetString()?.TrimStart('#');
        if (hex is not { Length: 6 })
            return false;

        var span = hex.AsSpan();
        if (byte.TryParse(span[..2], NumberStyles.HexNumber, null, out var r) &&
            byte.TryParse(span[2..4], NumberStyles.HexNumber, null, out var g) &&
            byte.TryParse(span[4..6], NumberStyles.HexNumber, null, out var b))
        {
            packed = Core.Voxels.VoxelColor.Pack(r, g, b);
            return true;
        }

        return false;
    }

    /// <summary>Reads an int triple given either as a JSON array <c>[x,y,z]</c> or as a value.</summary>
    protected static bool TryVec3(JsonElement input, string name, out float x, out float y, out float z)
    {
        x = y = z = 0;
        if (input.ValueKind != JsonValueKind.Object ||
            !input.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Array ||
            v.GetArrayLength() != 3)
            return false;
        x = (float)v[0].GetDouble();
        y = (float)v[1].GetDouble();
        z = (float)v[2].GetDouble();
        return true;
    }

    protected static CommandResult MissingColor(string name = "color") =>
        CommandResult.Fail($"'{name}' is required and must be a #RRGGBB hex string");

    protected static CommandResult Missing(params string[] names) =>
        CommandResult.Fail($"missing/invalid integer argument(s): {string.Join(", ", names)}");
}
