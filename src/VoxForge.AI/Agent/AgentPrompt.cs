using System.Text;

namespace VoxForge.AI.Agent;

/// <summary>
/// Builds the agent's system prompt: the static operating manual (<c>Knowledge/agent-system.md</c>,
/// embedded) plus a live <c>SESSION</c> block with the real build volume and a brief hint about what
/// is already in the scene. Detailed topology is the agent's to fetch via <c>scan_environment</c>.
/// </summary>
public static class AgentPrompt
{
    private const string ResourceSuffix = "Knowledge.agent-system.md";

    private static readonly Lazy<string> Manual = new(Load);

    public static string System(SceneState scene) =>
        $"""
        {Manual.Value}

        ---

        {SessionBlock(scene)}
        """;

    private static string SessionBlock(SceneState scene)
    {
        var cx = scene.Width / 2;
        var cz = scene.Depth / 2;
        var sb = new StringBuilder();
        sb.AppendLine("# SESSION (live editor state)");
        sb.AppendLine();
        sb.AppendLine($"- Build volume: {scene.Width} (X) x {scene.Height} (Y) x {scene.Depth} (Z).");
        sb.AppendLine($"- Valid integer coords: X 0..{scene.Width - 1}, Y 0..{scene.Height - 1}, Z 0..{scene.Depth - 1}.");
        sb.AppendLine($"- Your cursor starts at the floor center ({cx},0,{cz}). Ground is Y=0.");
        sb.AppendLine();

        if (scene.IsEmpty)
        {
            sb.AppendLine("- The scene is currently EMPTY — you are building from scratch.");
        }
        else
        {
            sb.AppendLine($"- The scene already contains {scene.VoxelCount:N0} voxels.");
            if (scene.BoundsMin is { } mn && scene.BoundsMax is { } mx)
                sb.AppendLine($"- Existing geometry spans ({mn.X},{mn.Y},{mn.Z}) to ({mx.X},{mx.Y},{mx.Z}). Use scan_environment for detail.");
            if (scene.TopColors.Count > 0)
                sb.AppendLine($"- Colors in use: {string.Join(", ", scene.TopColors.Select(c => c.Hex))}.");
        }

        sb.AppendLine();
        if (scene.Palette.Count > 0)
            sb.AppendLine($"- User palette (prefer when it fits): {string.Join(", ", scene.Palette)}.");
        sb.AppendLine($"- User's selected color: {scene.ActiveColorHex}.");
        return sb.ToString().TrimEnd();
    }

    private static string Load()
    {
        var asm = typeof(AgentPrompt).Assembly;
        var name = asm.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(ResourceSuffix, StringComparison.Ordinal));
        if (name is null)
            return "You are VoxForge BuildBot, an autonomous voxel builder. Use the tools to build.";

        using var stream = asm.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Trim();
    }
}
