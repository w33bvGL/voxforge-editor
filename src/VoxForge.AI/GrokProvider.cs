namespace VoxForge.AI;

/// <summary>xAI Grok — OpenAI-compatible Chat Completions at api.x.ai.</summary>
public sealed class GrokProvider(string apiKey, string model)
    : OpenAiCompatibleProvider(Endpoint, "xAI Grok", DefaultModel, apiKey, model)
{
    public const string DefaultModel = "grok-4";
    private const string Endpoint = "https://api.x.ai/v1/chat/completions";
}
