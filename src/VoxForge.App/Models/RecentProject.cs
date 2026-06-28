namespace VoxForge.App.Models;

/// <summary>
/// A persisted entry in the "recent projects" list on the welcome screen.
/// Kept flat and serialization-friendly (see <c>RecentProjectsStore</c>).
/// </summary>
public sealed record RecentProject
{
    public required string Name { get; init; }

    public required string FilePath { get; init; }

    public required string DimensionsLabel { get; init; }

    public DateTime LastOpenedUtc { get; init; } = DateTime.UtcNow;

    /// <summary>Human-friendly "last opened" text for the UI.</summary>
    public string LastOpenedLabel
    {
        get
        {
            var delta = DateTime.UtcNow - LastOpenedUtc;
            return delta switch
            {
                { TotalMinutes: < 1 } => "just now",
                { TotalMinutes: < 60 } => $"{(int)delta.TotalMinutes}m ago",
                { TotalHours: < 24 } => $"{(int)delta.TotalHours}h ago",
                { TotalDays: < 7 } => $"{(int)delta.TotalDays}d ago",
                _ => LastOpenedUtc.ToLocalTime().ToString("d MMM yyyy"),
            };
        }
    }
}
