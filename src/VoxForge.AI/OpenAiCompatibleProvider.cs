using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace VoxForge.AI;

/// <summary>
/// Shared workhorse for any backend that speaks the OpenAI Chat Completions wire format
/// (OpenAI itself, OpenRouter, xAI Grok, …). Subclasses only supply the endpoint, brand name,
/// default model and any extra headers; the request/response handling lives here once.
/// </summary>
public abstract class OpenAiCompatibleProvider : IAiProvider
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };

    private readonly string _endpoint;
    private readonly string _defaultModel;
    private readonly IReadOnlyList<KeyValuePair<string, string>>? _extraHeaders;
    private readonly string _apiKey;
    private readonly string _model;

    protected OpenAiCompatibleProvider(
        string endpoint,
        string displayName,
        string defaultModel,
        string apiKey,
        string model,
        IReadOnlyList<KeyValuePair<string, string>>? extraHeaders = null)
    {
        _endpoint = endpoint;
        DisplayName = displayName;
        _defaultModel = defaultModel;
        _extraHeaders = extraHeaders;
        _apiKey = apiKey;
        _model = string.IsNullOrWhiteSpace(model) ? defaultModel : model;
    }

    public string DisplayName { get; }

    public async Task<string> CompleteAsync(string system, IReadOnlyList<AiMessage> history, CancellationToken ct)
    {
        var messages = new List<object> { new { role = "system", content = system } };
        foreach (var m in history)
            messages.Add(new { role = m.Role == AiRole.User ? "user" : "assistant", content = m.Text });

        var payload = JsonSerializer.Serialize(new { model = _model, messages, max_tokens = 8000 });

        using var request = new HttpRequestMessage(HttpMethod.Post, _endpoint)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        if (_extraHeaders is not null)
            foreach (var (name, value) in _extraHeaders)
                request.Headers.TryAddWithoutValidation(name, value);

        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new AiProviderException($"{DisplayName} {(int)response.StatusCode}: {Snippet(body)}");

        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("choices")[0]
                .GetProperty("message").GetProperty("content").GetString() ?? "";
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException)
        {
            throw new AiProviderException($"{DisplayName}: unexpected response shape. {Snippet(body)}");
        }
    }

    private static string Snippet(string s) => s.Length > 300 ? s[..300] : s;
}
