namespace VoxForge.AI;

/// <summary>A chat backend. Implementations talk to one vendor's API and return the assistant text.</summary>
public interface IAiProvider
{
    string DisplayName { get; }

    /// <summary>Send the system prompt + prior turns, return the assistant's raw reply text.</summary>
    Task<string> CompleteAsync(string system, IReadOnlyList<AiMessage> history, CancellationToken ct);
}

/// <summary>Thrown for HTTP/auth failures so the UI can surface a readable message.</summary>
public sealed class AiProviderException(string message) : Exception(message);

public static class AiProviderFactory
{
    public static IAiProvider Create(AiConfig config) => config.Provider switch
    {
        AiProviderKind.Anthropic => new AnthropicProvider(config.ApiKey, config.Model),
        AiProviderKind.OpenAI => new OpenAiProvider(config.ApiKey, config.Model),
        AiProviderKind.Gemini => new GeminiProvider(config.ApiKey, config.Model),
        AiProviderKind.OpenRouter => new OpenRouterProvider(config.ApiKey, config.Model),
        AiProviderKind.Grok => new GrokProvider(config.ApiKey, config.Model),
        _ => throw new ArgumentOutOfRangeException(nameof(config)),
    };
}
