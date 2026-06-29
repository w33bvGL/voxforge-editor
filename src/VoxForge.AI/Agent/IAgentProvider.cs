using System.Text.Json;

namespace VoxForge.AI.Agent;

/// <summary>One piece of a conversation turn. Tool-use conversations interleave text with
/// <see cref="ToolUseBlock"/> (model → us) and <see cref="ToolResultBlock"/> (us → model).</summary>
public abstract record ContentBlock;

public sealed record TextBlockContent(string Text) : ContentBlock;

/// <summary>The model asking to call a tool. <see cref="Input"/> is a detached (cloned) element,
/// safe to keep after the response document is disposed.</summary>
public sealed record ToolUseBlock(string Id, string Name, JsonElement Input) : ContentBlock;

/// <summary>Our reply to a <see cref="ToolUseBlock"/>: the command's status text fed back to the model.</summary>
public sealed record ToolResultBlock(string ToolUseId, string Content, bool IsError = false) : ContentBlock;

/// <summary>One conversation turn as the providers see it.</summary>
public sealed record AgentMessage(AiRole Role, IReadOnlyList<ContentBlock> Content)
{
    public static AgentMessage UserText(string text) =>
        new(AiRole.User, [new TextBlockContent(text)]);
}

/// <summary>A tool the model may call: name, description and a JSON-Schema for its input. The
/// <see cref="InputSchema"/> is a cloned element owned by us and safe to serialize repeatedly.</summary>
public sealed record ToolSchema(string Name, string Description, JsonElement InputSchema);

public enum StopReason { EndTurn, ToolUse, MaxTokens, Refusal }

public readonly record struct TokenUsage(int Input, int Output)
{
    public static TokenUsage operator +(TokenUsage a, TokenUsage b) =>
        new(a.Input + b.Input, a.Output + b.Output);
}

/// <summary>The model's response for one turn: its content blocks plus why it stopped.</summary>
public sealed record AgentTurn(IReadOnlyList<ContentBlock> Content, StopReason Stop, TokenUsage Usage);

public sealed record AgentRequest(
    string System,
    IReadOnlyList<AgentMessage> History,
    IReadOnlyList<ToolSchema> Tools,
    int MaxTokens);

/// <summary>A chat backend that supports native tool-use. One call = one model turn; the
/// <see cref="AgentRunner"/> drives the multi-turn loop.</summary>
public interface IAgentProvider
{
    string DisplayName { get; }

    Task<AgentTurn> ContinueAsync(AgentRequest request, CancellationToken ct);
}
