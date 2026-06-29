namespace VoxForge.AI.Agent;

/// <summary>Budgets and tuning for one agent run.</summary>
public sealed record AgentOptions(
    int MaxSteps = 40,
    int MaxTokensPerTurn = 4096,
    int MaxOutputVoxels = 200_000);
