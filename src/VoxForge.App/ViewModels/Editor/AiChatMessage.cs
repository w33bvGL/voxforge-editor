namespace VoxForge.App.ViewModels.Editor;

/// <summary>One bubble in the AI assistant transcript.</summary>
public sealed class AiChatMessage(bool isUser, string text, bool isError = false)
{
    public bool IsUser { get; } = isUser;

    public bool IsAssistant => !IsUser;

    public string Text { get; } = text;

    public bool IsError { get; } = isError;
}
