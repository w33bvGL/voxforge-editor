using System.Numerics;

namespace VoxForge.Render;

/// <summary>Per-frame display toggles the viewport passes down from the editor settings.</summary>
public sealed class RenderOptions
{
    public bool ShowGrid { get; set; } = true;

    public bool ShowAxes { get; set; } = true;

    /// <summary>Build-volume size in voxels; sizes the ground grid and the bounding frame.</summary>
    public Vector3 GridSize { get; set; } = new(32, 32, 32);

    /// <summary>Optional hover highlight (the cell a tool would write), drawn as a wire cube.</summary>
    public (int X, int Y, int Z)? HighlightVoxel { get; set; }

    public Vector3 BackgroundColor { get; set; } = new(0.082f, 0.090f, 0.122f);
}
