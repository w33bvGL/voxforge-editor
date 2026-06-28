using System.Text;
using System.Text.Json;

namespace VoxForge.AI;

/// <summary>Google Gemini backend (generateContent) over HttpClient.</summary>
public sealed class GeminiProvider : IAiProvider
{
    public const string DefaultModel = "gemini-2.0-flash";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(2) };

    private readonly string _apiKey;
    private readonly string _model;

    public GeminiProvider(string apiKey, string model)
    {
        _apiKey = apiKey;
        _model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;
    }

    public string DisplayName => "Google Gemini";

    public async Task<string> CompleteAsync(string system, IReadOnlyList<AiMessage> history, CancellationToken ct)
    {
        var contents = history.Select(m => new
        {
            role = m.Role == AiRole.User ? "user" : "model",
            parts = new[] { new { text = m.Text } },
        }).ToArray();

        var payload = JsonSerializer.Serialize(new
        {
            system_instruction = new { parts = new[] { new { text = system } } },
            contents,
        });

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={Uri.EscapeDataString(_apiKey)}";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };

        using var response = await Http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new AiProviderException($"Gemini {(int)response.StatusCode}: {Snippet(body)}");

        try
        {
            using var doc = JsonDocument.Parse(body);
            var parts = doc.RootElement.GetProperty("candidates")[0]
                .GetProperty("content").GetProperty("parts");
            var sb = new StringBuilder();
            foreach (var p in parts.EnumerateArray())
                if (p.TryGetProperty("text", out var t))
                    sb.Append(t.GetString());
            return sb.ToString();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException)
        {
            throw new AiProviderException($"Gemini: unexpected response shape. {Snippet(body)}");
        }
    }

    private static string Snippet(string s) => s.Length > 300 ? s[..300] : s;
}
