using System.Text;
using Anthropic;
using Anthropic.Models.Messages;

namespace VoxForge.AI;

/// <summary>Claude backend via the official Anthropic SDK.</summary>
public sealed class AnthropicProvider : IAiProvider
{
    public const string DefaultModel = "claude-opus-4-8";

    private readonly AnthropicClient _client;
    private readonly string _model;

    public AnthropicProvider(string apiKey, string model)
    {
        _client = new AnthropicClient { ApiKey = apiKey };
        _model = string.IsNullOrWhiteSpace(model) ? DefaultModel : model;
    }

    public string DisplayName => "Anthropic Claude";

    public async Task<string> CompleteAsync(string system, IReadOnlyList<AiMessage> history, CancellationToken ct)
    {
        var messages = history
            .Select(m => new MessageParam
            {
                Role = m.Role == AiRole.User ? Role.User : Role.Assistant,
                Content = m.Text,
            })
            .ToList();

        try
        {
            var response = await _client.Messages.Create(new MessageCreateParams
            {
                Model = _model,
                MaxTokens = 8000,
                System = system,
                Messages = messages,
            }, ct);

            var sb = new StringBuilder();
            foreach (var block in response.Content)
                if (block.TryPickText(out TextBlock? text) && text is not null)
                    sb.Append(text.Text);
            return sb.ToString();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new AiProviderException($"Anthropic request failed: {ex.Message}");
        }
    }
}
