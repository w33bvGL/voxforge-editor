using System.Text.Json;
using VoxForge.AI.Agent.Tools;

namespace VoxForge.AI.Agent;

/// <summary>
/// The catalogue of tools offered to the model. Exposes their <see cref="Schemas"/> for the request
/// and <see cref="Dispatch"/>es an incoming tool call to the matching tool. Unknown names and
/// malformed input never throw — they come back as a failed <see cref="CommandResult"/> so the model
/// can correct itself on the next turn.
/// </summary>
public sealed class ToolRegistry
{
    private readonly Dictionary<string, IAgentTool> _tools;

    public ToolRegistry(IEnumerable<IAgentTool> tools)
    {
        _tools = tools.ToDictionary(t => t.Schema.Name, StringComparer.Ordinal);
        Schemas = _tools.Values.Select(t => t.Schema).ToList();
    }

    public IReadOnlyList<ToolSchema> Schemas { get; }

    /// <summary>The default builder toolset (perception + granular + batch + finish).</summary>
    public static ToolRegistry Default() => new(
    [
        new ScanTool(),
        new RaycastTool(),
        new MoveTool(),
        new PlaceBlockTool(),
        new DeleteBlockTool(),
        new FillBoxTool(),
        new FillSphereTool(),
        new LineTool(),
        new PaintRegionTool(),
        new FinishTool(),
    ]);

    public CommandResult Dispatch(string name, JsonElement input, IWorldEnvironment world)
    {
        if (!_tools.TryGetValue(name, out var tool))
            return CommandResult.Fail($"unknown tool '{name}'");
        try
        {
            return tool.Invoke(input, world);
        }
        catch (Exception ex)
        {
            return CommandResult.Fail($"tool '{name}' failed: {ex.Message}");
        }
    }
}
