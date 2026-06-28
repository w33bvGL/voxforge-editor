namespace VoxForge.App.Models;

/// <summary>User preferences, persisted to <c>settings.json</c>.</summary>
public sealed class AppSettings
{
    public string Theme { get; set; } = "Dark";

    public string Language { get; set; } = "en";

    public int DefaultProjectSize { get; set; } = 32;

    public bool ShowViewportGrid { get; set; } = true;

    public bool ShowViewportAxes { get; set; } = true;

    public int MaxRecentProjects { get; set; } = 12;
}
