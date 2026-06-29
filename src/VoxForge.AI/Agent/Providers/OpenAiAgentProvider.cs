using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace VoxForge.AI.Agent.Providers;

/// <summary>
/// Tool-use over the OpenAI Chat Completions wire format (OpenAI, xAI Grok, OpenRouter). Tool call
/// arguments are JSON-encoded strings on this protocol, so we (de)serialize <see cref="JsonElement"/>
/// to/from strings at the boundary.
/// </summary>
public sealed class OpenAiAgentProvider : IAgentProvider
{
    private readonly string _endpoint;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly IReadOnlyList<KeyValuePair<string, string>>? _extraHeaders;

    public OpenAiAgentProvider(
        string displayName, string endpoint, string apiKey, string model, string defaultModel,
        IReadOnlyList<KeyValuePair<string, string>>? extraHeaders = null)
    {
        DisplayName = displayName;
        _endpoint = endpoint;
        _apiKey = apiKey;
        _model = string.IsNullOrWhiteSpace(model) ? defaultModel : model;
        _extraHeaders = extraHeaders;
    }

    public string DisplayName { get; }

    public async Task<AgentTurn> ContinueAsync(AgentRequest request, CancellationToken ct)
    {
        var messages = new List<object> { new Dictionary<string, object?> { ["role"] = "system", ["content"] = request.System } };
        foreach (var m in request.History)
            AppendMessage(messages, m);

        var tools = request.Tools.Select(t => new Dictionary<string, object?>
        {
            ["type"] = "function",
            ["function"] = new Dictionary<string, object?>
            {
                ["name"] = t.Name,
                ["description"] = t.Description,
                ["parameters"] = t.InputSchema,
            },
        }).ToList();

        var body = JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["model"] = _model,
            ["max_tokens"] = request.MaxTokens,
            ["messages"] = messages,
            ["tools"] = tools,
            ["tool_choice"] = "auto",
        });

        using var req = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        if (_extraHeaders is not null)
            foreach (var (k, v) in _extraHeaders)
                req.Headers.TryAddWithoutValidation(k, v);

        var root = await AgentHttp.SendAsync(req, DisplayName, ct);

        var choice = root.GetProperty("choices")[0];
        var message = choice.GetProperty("message");
        var blocks = new List<ContentBlock>();

        if (message.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String)
        {
            var text = c.GetString();
            if (!string.IsNullOrEmpty(text))
                blocks.Add(new TextBlockContent(text));
        }

        if (message.TryGetProperty("tool_calls", out var calls) && calls.ValueKind == JsonValueKind.Array)
            foreach (var call in calls.EnumerateArray())
            {
                var fn = call.GetProperty("function");
                var args = fn.TryGetProperty("arguments", out var a) ? a.GetString() : null;
                blocks.Add(new ToolUseBlock(
                    call.TryGetProperty("id", out var id) ? id.GetString() ?? "" : "",
                    fn.GetProperty("name").GetString() ?? "",
                    ParseArgs(args)));
            }

        var finish = choice.TryGetProperty("finish_reason", out var fr) ? fr.GetString() : null;
        var usage = root.TryGetProperty("usage", out var u)
            ? new TokenUsage(GetInt(u, "prompt_tokens"), GetInt(u, "completion_tokens"))
            : default;

        return new AgentTurn(blocks, MapStop(finish), usage);
    }

    private static void AppendMessage(List<object> messages, AgentMessage m)
    {
        // Tool results become separate role:"tool" messages on this protocol.
        var toolResults = m.Content.OfType<ToolResultBlock>().ToList();
        if (toolResults.Count > 0)
        {
            foreach (var tr in toolResults)
                messages.Add(new Dictionary<string, object?>
                {
                    ["role"] = "tool",
                    ["tool_call_id"] = tr.ToolUseId,
                    ["content"] = tr.Content,
                });
            return;
        }

        var text = string.Concat(m.Content.OfType<TextBlockContent>().Select(t => t.Text));
        var toolUses = m.Content.OfType<ToolUseBlock>().ToList();

        if (m.Role == AiRole.Assistant && toolUses.Count > 0)
        {
            messages.Add(new Dictionary<string, object?>
            {
                ["role"] = "assistant",
                ["content"] = text.Length > 0 ? text : null,
                ["tool_calls"] = toolUses.Select(tu => new Dictionary<string, object?>
                {
                    ["id"] = tu.Id,
                    ["type"] = "function",
                    ["function"] = new Dictionary<string, object?>
                    {
                        ["name"] = tu.Name,
                        ["arguments"] = JsonSerializer.Serialize(tu.Input),
                    },
                }).ToList(),
            });
            return;
        }

        messages.Add(new Dictionary<string, object?>
        {
            ["role"] = m.Role == AiRole.User ? "user" : "assistant",
            ["content"] = text,
        });
    }

    private static JsonElement ParseArgs(string? args)
    {
        if (string.IsNullOrWhiteSpace(args))
            return EmptyObject();
        try
        {
            using var doc = JsonDocument.Parse(args);
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            return EmptyObject();
        }
    }

    private static JsonElement EmptyObject()
    {
        using var doc = JsonDocument.Parse("{}");
        return doc.RootElement.Clone();
    }

    private static StopReason MapStop(string? s) => s switch
    {
        "tool_calls" => StopReason.ToolUse,
        "length" => StopReason.MaxTokens,
        "content_filter" => StopReason.Refusal,
        _ => StopReason.EndTurn,
    };

    private static int GetInt(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.TryGetInt32(out var i) ? i : 0;
}
