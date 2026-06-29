using System.Text;
using System.Text.Json;

namespace VoxForge.AI.Agent.Providers;

/// <summary>
/// Claude tool-use over the raw Anthropic Messages API. Raw HTTP (rather than the SDK's typed tool
/// model) keeps full control of the <c>tool_use</c>/<c>tool_result</c> block shapes and avoids
/// coupling to a specific SDK version.
/// </summary>
public sealed class AnthropicAgentProvider(string apiKey, string model) : IAgentProvider
{
    public const string DefaultModel = "claude-opus-4-8";
    private const string Endpoint = "https://api.anthropic.com/v1/messages";
    private const string Version = "2023-06-01";

    private readonly string _model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;

    public string DisplayName => "Anthropic Claude";

    public async Task<AgentTurn> ContinueAsync(AgentRequest request, CancellationToken ct)
    {
        var tools = request.Tools.Select(t => new Dictionary<string, object?>
        {
            ["name"] = t.Name,
            ["description"] = t.Description,
            ["input_schema"] = t.InputSchema,
        }).ToList();

        var messages = request.History.Select(ToMessage).ToList();

        var body = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["model"] = _model,
            ["max_tokens"] = request.MaxTokens,
            ["system"] = request.System,
            ["tools"] = tools,
            ["messages"] = messages,
        });

        using var req = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        req.Headers.TryAddWithoutValidation("x-api-key", apiKey);
        req.Headers.TryAddWithoutValidation("anthropic-version", Version);

        var root = await AgentHttp.SendAsync(req, DisplayName, ct);

        var blocks = new List<ContentBlock>();
        if (root.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
            foreach (var block in content.EnumerateArray())
            {
                var type = block.GetProperty("type").GetString();
                if (type == "text")
                    blocks.Add(new TextBlockContent(block.GetProperty("text").GetString() ?? ""));
                else if (type == "tool_use")
                    blocks.Add(new ToolUseBlock(
                        block.GetProperty("id").GetString() ?? "",
                        block.GetProperty("name").GetString() ?? "",
                        block.GetProperty("input").Clone()));
            }

        var stop = root.TryGetProperty("stop_reason", out var sr) ? sr.GetString() : null;
        var usage = root.TryGetProperty("usage", out var u)
            ? new TokenUsage(GetInt(u, "input_tokens"), GetInt(u, "output_tokens"))
            : default;

        return new AgentTurn(blocks, MapStop(stop), usage);
    }

    private static Dictionary<string, object?> ToMessage(AgentMessage m)
    {
        var content = new List<object>();
        foreach (var b in m.Content)
            content.Add(b switch
            {
                TextBlockContent t => new Dictionary<string, object?> { ["type"] = "text", ["text"] = t.Text },
                ToolUseBlock tu => new Dictionary<string, object?>
                {
                    ["type"] = "tool_use",
                    ["id"] = tu.Id,
                    ["name"] = tu.Name,
                    ["input"] = tu.Input,
                },
                ToolResultBlock tr => new Dictionary<string, object?>
                {
                    ["type"] = "tool_result",
                    ["tool_use_id"] = tr.ToolUseId,
                    ["content"] = tr.Content,
                    ["is_error"] = tr.IsError,
                },
                _ => new Dictionary<string, object?> { ["type"] = "text", ["text"] = "" },
            });

        return new Dictionary<string, object?>
        {
            ["role"] = m.Role == AiRole.User ? "user" : "assistant",
            ["content"] = content,
        };
    }

    private static StopReason MapStop(string? s) => s switch
    {
        "tool_use" => StopReason.ToolUse,
        "max_tokens" => StopReason.MaxTokens,
        "refusal" => StopReason.Refusal,
        _ => StopReason.EndTurn,
    };

    private static int GetInt(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.TryGetInt32(out var i) ? i : 0;
}
