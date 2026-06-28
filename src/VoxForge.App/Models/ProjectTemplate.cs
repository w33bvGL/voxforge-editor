namespace VoxForge.App.Models;

/// <summary>
/// A starting-size preset shown in the New Project screen (à la Photoshop's document presets).
/// </summary>
public sealed record ProjectTemplate(string Name, string Description, VoxelDimensions Dimensions)
{
    /// <summary>The curated presets offered by default, smallest → largest.</summary>
    public static IReadOnlyList<ProjectTemplate> Defaults { get; } =
    [
        new("Sprite", "Tiny icons & item models", VoxelDimensions.Cube(16)),
        new("Character", "Single-chunk character", VoxelDimensions.Cube(32)),
        new("Prop", "Detailed props & weapons", new VoxelDimensions(64, 64, 64)),
        new("Scene", "Multi-chunk environment", new VoxelDimensions(128, 128, 128)),
        new("Terrain", "Large landscapes", new VoxelDimensions(256, 128, 256)),
    ];
}
