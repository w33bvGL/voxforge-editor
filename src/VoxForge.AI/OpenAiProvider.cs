using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace VoxForge.AI;

/// <summary>OpenAI Chat Completions backend over HttpClient (no official C# SDK is mandated here).</summary>
public sealed class OpenAiProvider : IAiProvider
{
    public const string DefaultModel = "gpt-4o";
    private const string Endpoint = "https://api.openai.com/v1/chat/completions";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };

    private readonly string _apiKey;
    private readonly string _model;

    public OpenAiProvider(string apiKey, string model)
    {
        _apiKey = apiKey;
        _model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;
    }

    public string DisplayName => "OpenAI ChatGPT";

    public async Task<string> CompleteAsync(string system, IReadOnlyList<AiMessage> history, CancellationToken ct)
    {
        var messages = new List<object> { new { role = "system", content = system } };
        foreach (var m in history)
            messages.Add(new { role = m.Role == AiRole.User ? "user" : "assistant", content = m.Text });

        var payload = JsonSerializer.Serialize(new { model = _model, messages, max_tokens = 4000 });

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new AiProviderException($"OpenAI {(int)response.StatusCode}: {Snippet(body)}");

        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("choices")[0]
                .GetProperty("message").GetProperty("content").GetString() ?? "";
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException)
        {
            throw new AiProviderException($"OpenAI: unexpected response shape. {Snippet(body)}");
        }
    }

    private static string Snippet(string s) => s.Length > 300 ? s[..300] : s;
}
