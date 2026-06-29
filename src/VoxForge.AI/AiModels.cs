using VoxForge.Core.Voxels;

namespace VoxForge.AI;

/// <summary>Which backend an <see cref="IAiProvider"/> talks to.</summary>
public enum AiProviderKind
{
    Anthropic,
    OpenAI,
    Gemini,
    OpenRouter,
    Grok,
}

public enum AiRole
{
    User,
    Assistant,
}

/// <summary>One turn of the conversation as the providers see it (text only).</summary>
public readonly record struct AiMessage(AiRole Role, string Text);

/// <summary>Everything a provider needs to authenticate and pick a model.</summary>
public sealed record AiConfig(AiProviderKind Provider, string ApiKey, string Model)
{
    public bool IsReady => !string.IsNullOrWhiteSpace(ApiKey);
}

/// <summary>Selectable models we expose per provider in Settings.</summary>
public static class AiCatalog
{
    public static readonly IReadOnlyList<string> Anthropic =
    [
        "claude-opus-4-8",
        "claude-sonnet-4-6",
        "claude-haiku-4-5-20251001",
    ];

    public static readonly IReadOnlyList<string> OpenAI =
    [
        "gpt-4o",
        "gpt-4o-mini",
        "gpt-4.1",
        "o4-mini",
    ];

    public static readonly IReadOnlyList<string> Gemini =
    [
        "gemini-2.0-flash",
        "gemini-2.5-flash",
        "gemini-2.5-pro",
    ];

    public static readonly IReadOnlyList<string> OpenRouter =
    [
        "openai/gpt-4o",
        "anthropic/claude-sonnet-4",
        "google/gemini-2.5-pro",
        "x-ai/grok-4",
        "meta-llama/llama-3.3-70b-instruct",
    ];

    public static readonly IReadOnlyList<string> Grok =
    [
        "grok-4",
        "grok-3",
        "grok-3-mini",
    ];

    public static IReadOnlyList<string> For(string? provider) => provider switch
    {
        "Anthropic" => Anthropic,
        "OpenAI" => OpenAI,
        "Gemini" => Gemini,
        "OpenRouter" => OpenRouter,
        "Grok" => Grok,
        _ => [],
    };
}

/// <summary>A primitive the model can emit to sculpt voxels.</summary>
public enum BuildOpKind
{
    Voxel,
    Box,
    Sphere,
}

/// <summary>One geometry instruction. Unused coordinates are simply ignored per kind.</summary>
public sealed record BuildOp(BuildOpKind Kind, int X, int Y, int Z, int X2, int Y2, int Z2, int Radius, uint Color);

/// <summary>
/// The structured result we ask every model to return: a short human summary plus a list of
/// primitive ops. <see cref="Expand"/> flattens it to concrete voxels the workspace can apply.
/// </summary>
public sealed record VoxelBuildPlan(string Summary, bool ClearFirst, IReadOnlyList<BuildOp> Ops)
{
    /// <summary>Flatten ops to (x,y,z,packedColor), clipped to the build volume.</summary>
    public IEnumerable<(int X, int Y, int Z, uint Color)> Expand(int width, int height, int depth)
    {
        bool In(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < width && y < height && z < depth;

        foreach (var op in Ops)
        {
            switch (op.Kind)
            {
                case BuildOpKind.Voxel:
                    if (In(op.X, op.Y, op.Z))
                        yield return (op.X, op.Y, op.Z, op.Color);
                    break;

                case BuildOpKind.Box:
                    int x0 = Math.Min(op.X, op.X2), x1 = Math.Max(op.X, op.X2);
                    int y0 = Math.Min(op.Y, op.Y2), y1 = Math.Max(op.Y, op.Y2);
                    int z0 = Math.Min(op.Z, op.Z2), z1 = Math.Max(op.Z, op.Z2);
                    for (var y = y0; y <= y1; y++)
                        for (var z = z0; z <= z1; z++)
                            for (var x = x0; x <= x1; x++)
                                if (In(x, y, z))
                                    yield return (x, y, z, op.Color);
                    break;

                case BuildOpKind.Sphere:
                    var r = Math.Max(0, op.Radius);
                    var r2 = (r + 0.5) * (r + 0.5);
                    for (var dy = -r; dy <= r; dy++)
                        for (var dz = -r; dz <= r; dz++)
                            for (var dx = -r; dx <= r; dx++)
                                if (dx * dx + dy * dy + dz * dz <= r2)
                                {
                                    int x = op.X + dx, y = op.Y + dy, z = op.Z + dz;
                                    if (In(x, y, z))
                                        yield return (x, y, z, op.Color);
                                }
                    break;
            }
        }
    }
}
