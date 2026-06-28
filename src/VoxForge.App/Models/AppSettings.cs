namespace VoxForge.App.Models;

/// <summary>User preferences, persisted to <c>settings.json</c>.</summary>
public sealed class AppSettings
{
    public string Theme { get; set; } = "Dark";

    /// <summary>UI language code (e.g. <c>en</c>, <c>ru</c>, <c>hy</c>); see <c>Localization/AppLanguage</c>.</summary>
    public string Language { get; set; } = "en";

    /// <summary>Default extent pre-filled in the New Project screen.</summary>
    public int DefaultProjectSize { get; set; } = 32;

    public bool ShowViewportGrid { get; set; } = true;

    public bool ShowViewportAxes { get; set; } = true;

    /// <summary>Cap on how many entries the welcome screen remembers.</summary>
    public int MaxRecentProjects { get; set; } = 12;
}
