namespace VoxForge.AI;

/// <summary>OpenRouter — an OpenAI-compatible gateway in front of many vendors' models.</summary>
public sealed class OpenRouterProvider(string apiKey, string model)
    : OpenAiCompatibleProvider(Endpoint, "OpenRouter", DefaultModel, apiKey, model, Headers)
{
    public const string DefaultModel = "openai/gpt-4o";
    private const string Endpoint = "https://openrouter.ai/api/v1/chat/completions";

    // Optional attribution headers OpenRouter recommends; harmless if ignored.
    private static readonly IReadOnlyList<KeyValuePair<string, string>> Headers =
    [
        new("HTTP-Referer", "https://github.com/voxforge"),
        new("X-Title", "VoxForge"),
    ];
}
