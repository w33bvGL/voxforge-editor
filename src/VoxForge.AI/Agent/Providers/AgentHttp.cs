using System.Text.Json;

namespace VoxForge.AI.Agent.Providers;

/// <summary>Shared HttpClient and response handling for the raw-HTTP agent providers.</summary>
internal static class AgentHttp
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(3) };

    /// <summary>Sends the request, throws <see cref="AiProviderException"/> on failure, and returns
    /// the parsed root element. The caller owns nothing — the element is cloned so the document can
    /// be disposed here.</summary>
    public static async Task<JsonElement> SendAsync(HttpRequestMessage req, string brand, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await Http.SendAsync(req, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new AiProviderException($"{brand} request failed: {ex.Message}");
        }

        using (response)
        {
            var bodyText = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
                throw new AiProviderException($"{brand} {(int)response.StatusCode}: {Snippet(bodyText)}");

            try
            {
                using var doc = JsonDocument.Parse(bodyText);
                return doc.RootElement.Clone();
            }
            catch (JsonException)
            {
                throw new AiProviderException($"{brand}: unexpected response shape. {Snippet(bodyText)}");
            }
        }
    }

    private static string Snippet(string s) => s.Length > 400 ? s[..400] : s;
}
