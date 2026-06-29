using System.Text.Json;

namespace VoxForge.AI.Agent;

/// <summary>
/// One tool exposed to the model. Pairs a <see cref="ToolSchema"/> (what the model sees) with an
/// <see cref="Invoke"/> that validates the model's JSON arguments and runs a command against the
/// world, returning the status that becomes the tool result.
/// </summary>
public interface IAgentTool
{
    ToolSchema Schema { get; }

    CommandResult Invoke(JsonElement input, IWorldEnvironment world);
}
