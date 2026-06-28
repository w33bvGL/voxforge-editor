namespace VoxForge.AI;

/// <summary>OpenAI Chat Completions backend.</summary>
public sealed class OpenAiProvider(string apiKey, string model)
    : OpenAiCompatibleProvider(Endpoint, "OpenAI ChatGPT", DefaultModel, apiKey, model)
{
    public const string DefaultModel = "gpt-4o";
    private const string Endpoint = "https://api.openai.com/v1/chat/completions";
}
