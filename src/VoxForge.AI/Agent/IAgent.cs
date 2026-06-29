namespace VoxForge.AI.Agent;

/// <summary>One completed action in the loop, surfaced live so the UI can show the agent working.</summary>
public sealed record AgentStep(int Index, string? Thought, string ToolName, CommandResult Result);

/// <summary>The outcome of a whole run.</summary>
public sealed record AgentResult(
    string FinalText,
    int Steps,
    int VoxelsWritten,
    TokenUsage Usage,
    bool Completed);

/// <summary>Drives the perceive → decide → act → feedback loop to a finish or a budget limit.</summary>
public interface IAgent
{
    Task<AgentResult> RunAsync(string goal, CancellationToken ct);

    /// <summary>Raised after every tool call (read or write) for live progress display.</summary>
    event Action<AgentStep>? StepCompleted;
}
