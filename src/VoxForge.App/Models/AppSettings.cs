namespace VoxForge.App.Models;

public sealed class AppSettings
{
    public string Theme { get; set; } = "Dark";

    public string Language { get; set; } = "en";

    public int DefaultProjectSize { get; set; } = 32;

    public bool ShowViewportGrid { get; set; } = true;

    public bool ShowViewportAxes { get; set; } = true;

    public int MaxRecentProjects { get; set; } = 12;

    public bool ShowGizmo { get; set; } = true;

    public string GizmoCorner { get; set; } = "TopRight";

    public string AiProvider { get; set; } = "None";

    public string AiMode { get; set; } = "Agent";

    public string AnthropicApiKey { get; set; } = "";
    public string OpenAiApiKey { get; set; } = "";
    public string GeminiApiKey { get; set; } = "";
    public string OpenRouterApiKey { get; set; } = "";
    public string GrokApiKey { get; set; } = "";

    public string AnthropicModel { get; set; } = "claude-opus-4-8";
    public string OpenAiModel { get; set; } = "gpt-4o";
    public string GeminiModel { get; set; } = "gemini-2.0-flash";
    public string OpenRouterModel { get; set; } = "openai/gpt-4o";
    public string GrokModel { get; set; } = "grok-4";
}
