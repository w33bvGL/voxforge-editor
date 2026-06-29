using VoxForge.AI.Agent.Providers;

namespace VoxForge.AI.Agent;

/// <summary>Builds the tool-use provider for the configured backend (mirrors <see cref="AiProviderFactory"/>).</summary>
public static class AgentProviderFactory
{
    private static readonly IReadOnlyList<KeyValuePair<string, string>> OpenRouterHeaders =
    [
        new("HTTP-Referer", "https://github.com/voxforge"),
        new("X-Title", "VoxForge"),
    ];

    public static IAgentProvider Create(AiConfig config) => config.Provider switch
    {
        AiProviderKind.Anthropic => new AnthropicAgentProvider(config.ApiKey, config.Model),
        AiProviderKind.Gemini => new GeminiAgentProvider(config.ApiKey, config.Model),
        AiProviderKind.OpenAI => new OpenAiAgentProvider(
            "OpenAI ChatGPT", "https://api.openai.com/v1/chat/completions",
            config.ApiKey, config.Model, "gpt-4o"),
        AiProviderKind.Grok => new OpenAiAgentProvider(
            "xAI Grok", "https://api.x.ai/v1/chat/completions",
            config.ApiKey, config.Model, "grok-4"),
        AiProviderKind.OpenRouter => new OpenAiAgentProvider(
            "OpenRouter", "https://openrouter.ai/api/v1/chat/completions",
            config.ApiKey, config.Model, "openai/gpt-4o", OpenRouterHeaders),
        _ => throw new ArgumentOutOfRangeException(nameof(config)),
    };
}
