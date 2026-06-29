using System.Text;
using System.Text.Json;

namespace VoxForge.AI.Agent.Providers;

/// <summary>
/// Tool-use over Gemini's generateContent API (functionDeclarations / functionCall /
/// functionResponse). Gemini matches results to calls by function <em>name</em> rather than an id,
/// so this provider uses the function name as the synthetic tool-use id.
/// </summary>
public sealed class GeminiAgentProvider(string apiKey, string model) : IAgentProvider
{
    public const string DefaultModel = "gemini-2.0-flash";

    private readonly string _model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;

    public string DisplayName => "Google Gemini";

    public async Task<AgentTurn> ContinueAsync(AgentRequest request, CancellationToken ct)
    {
        var contents = request.History.Select(ToContent).ToList();

        var declarations = request.Tools.Select(t => new Dictionary<string, object?>
        {
            ["name"] = t.Name,
            ["description"] = t.Description,
            ["parameters"] = t.InputSchema,
        }).ToList();

        var body = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["system_instruction"] = new Dictionary<string, object?>
            {
                ["parts"] = new[] { new Dictionary<string, object?> { ["text"] = request.System } },
            },
            ["contents"] = contents,
            ["tools"] = new[] { new Dictionary<string, object?> { ["functionDeclarations"] = declarations } },
        });

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={Uri.EscapeDataString(apiKey)}";
        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };

        var root = await AgentHttp.SendAsync(req, DisplayName, ct);

        var blocks = new List<ContentBlock>();
        var hasCall = false;
        if (root.TryGetProperty("candidates", out var cands) && cands.GetArrayLength() > 0 &&
            cands[0].TryGetProperty("content", out var content) &&
            content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array)
        {
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                {
                    var text = t.GetString();
                    if (!string.IsNullOrEmpty(text))
                        blocks.Add(new TextBlockContent(text));
                }
                else if (part.TryGetProperty("functionCall", out var fc))
                {
                    hasCall = true;
                    var name = fc.GetProperty("name").GetString() ?? "";
                    var args = fc.TryGetProperty("args", out var a) ? a.Clone() : EmptyObject();
                    blocks.Add(new ToolUseBlock(name, name, args)); // id == name for Gemini
                }
            }
        }

        var usage = root.TryGetProperty("usageMetadata", out var u)
            ? new TokenUsage(GetInt(u, "promptTokenCount"), GetInt(u, "candidatesTokenCount"))
            : default;

        return new AgentTurn(blocks, hasCall ? StopReason.ToolUse : StopReason.EndTurn, usage);
    }

    private static Dictionary<string, object?> ToContent(AgentMessage m)
    {
        var parts = new List<object>();
        foreach (var b in m.Content)
            switch (b)
            {
                case TextBlockContent t:
                    parts.Add(new Dictionary<string, object?> { ["text"] = t.Text });
                    break;
                case ToolUseBlock tu:
                    parts.Add(new Dictionary<string, object?>
                    {
                        ["functionCall"] = new Dictionary<string, object?> { ["name"] = tu.Name, ["args"] = tu.Input },
                    });
                    break;
                case ToolResultBlock tr:
                    parts.Add(new Dictionary<string, object?>
                    {
                        ["functionResponse"] = new Dictionary<string, object?>
                        {
                            ["name"] = tr.ToolUseId, // == function name
                            ["response"] = new Dictionary<string, object?> { ["result"] = tr.Content },
                        },
                    });
                    break;
            }

        // Gemini roles: "user" and "model"; tool results are carried on a user turn.
        var role = m.Role == AiRole.Assistant ? "model" : "user";
        return new Dictionary<string, object?> { ["role"] = role, ["parts"] = parts };
    }

    private static JsonElement EmptyObject()
    {
        using var doc = JsonDocument.Parse("{}");
        return doc.RootElement.Clone();
    }

    private static int GetInt(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.TryGetInt32(out var i) ? i : 0;
}
