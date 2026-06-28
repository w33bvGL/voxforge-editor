namespace VoxForge.App.Models;

/// <summary>The outcome of the New Project dialog when the user confirms.</summary>
public sealed record NewProjectResult(string Name, VoxelDimensions Dimensions);
