using VoxForge.AI.Agent.Tools;

namespace VoxForge.AI.Agent;

/// <summary>
/// The agentic loop. Each iteration: ask the model for a turn (with the tool catalogue) → execute
/// every tool call against the <see cref="IWorldEnvironment"/> → feed the status of each back as a
/// tool result → repeat. Stops on <c>finish</c>, a plain text turn, the step budget, or cancellation.
/// The caller owns the world's <see cref="IWorldEnvironment.Flush"/> so the whole run lands as one
/// undo step.
/// </summary>
public sealed class AgentRunner(
    IAgentProvider provider,
    IWorldEnvironment world,
    ToolRegistry registry,
    string systemPrompt,
    AgentOptions options) : IAgent
{
    public event Action<AgentStep>? StepCompleted;

    public async Task<AgentResult> RunAsync(string goal, CancellationToken ct)
    {
        var history = new List<AgentMessage> { AgentMessage.UserText(goal) };
        var usage = default(TokenUsage);
        var steps = 0;
        var voxels = 0;
        var finalText = "";
        var completed = false;

        while (steps < options.MaxSteps && !ct.IsCancellationRequested)
        {
            var request = new AgentRequest(systemPrompt, history, registry.Schemas, options.MaxTokensPerTurn);
            var turn = await provider.ContinueAsync(request, ct);
            usage += turn.Usage;

            var thought = string.Concat(turn.Content.OfType<TextBlockContent>().Select(t => t.Text)).Trim();
            var toolUses = turn.Content.OfType<ToolUseBlock>().ToList();

            // No tool calls => the model is talking, not building. That ends the run.
            if (toolUses.Count == 0)
            {
                finalText = thought;
                completed = turn.Stop == StopReason.EndTurn;
                break;
            }

            history.Add(new AgentMessage(AiRole.Assistant, turn.Content));

            var results = new List<ContentBlock>(toolUses.Count);
            var finished = false;
            foreach (var call in toolUses)
            {
                if (string.Equals(call.Name, FinishTool.ToolName, StringComparison.Ordinal))
                {
                    var done = registry.Dispatch(call.Name, call.Input, world);
                    finalText = string.IsNullOrWhiteSpace(done.Message) ? thought : done.Message;
                    completed = true;
                    finished = true;
                    StepCompleted?.Invoke(new AgentStep(steps, thought, call.Name, done));
                    break;
                }

                var result = registry.Dispatch(call.Name, call.Input, world);
                voxels += result.VoxelsAffected;
                results.Add(new ToolResultBlock(call.Id, result.Message, !result.Ok));
                StepCompleted?.Invoke(new AgentStep(steps, thought, call.Name, result));
                steps++;

                thought = null; // attribute the thought only to the first call of the turn

                if (voxels > options.MaxOutputVoxels)
                {
                    finalText = $"Stopped: exceeded the voxel budget ({options.MaxOutputVoxels:N0}).";
                    finished = true;
                    break;
                }
            }

            if (finished)
                break;

            history.Add(new AgentMessage(AiRole.User, results));
        }

        if (string.IsNullOrWhiteSpace(finalText))
            finalText = completed ? "Done." : "Reached the step budget before finishing.";

        return new AgentResult(finalText, steps, voxels, usage, completed);
    }
}
