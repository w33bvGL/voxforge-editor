namespace VoxForge.App.ViewModels.Editor;

/// <summary>The editing tools from DESIGN.md → "Система инструментов".</summary>
public enum EditorToolKind
{
    Paint,
    Box,
    Fill,
    Eraser,
    Picker,
    Select,
    Move,
    Bone,
}

/// <summary>
/// A selectable tool in the left palette. <see cref="IconKey"/> is a Lucide icon name
/// resolved by the view to <c>Assets/Icons/lucide/&lt;name&gt;.svg</c>, so view-models stay
/// free of XAML types.
/// </summary>
public sealed class EditorTool(EditorToolKind kind, string name, string iconKey, string shortcut, string hint)
{
    public EditorToolKind Kind { get; } = kind;

    public string Name { get; } = name;

    public string IconKey { get; } = iconKey;

    /// <summary>Single-key shortcut shown in the tooltip (wired up once input lands).</summary>
    public string Shortcut { get; } = shortcut;

    public string Hint { get; } = hint;

    public string Tooltip => $"{Name}  ·  {Shortcut}";

    /// <summary>The default toolset, in palette order.</summary>
    public static IReadOnlyList<EditorTool> All { get; } =
    [
        new(EditorToolKind.Paint, "Paint", "brush", "B", "Add a single voxel"),
        new(EditorToolKind.Box, "Box", "box", "X", "Fill a rectangular region"),
        new(EditorToolKind.Fill, "Fill", "paint-bucket", "G", "Flood-fill connected voxels"),
        new(EditorToolKind.Eraser, "Eraser", "eraser", "E", "Remove voxels"),
        new(EditorToolKind.Picker, "Picker", "pipette", "I", "Sample a voxel's colour"),
        new(EditorToolKind.Select, "Select", "square-dashed", "S", "Select a region"),
        new(EditorToolKind.Move, "Move", "move", "M", "Move the selection"),
        new(EditorToolKind.Bone, "Bone", "bone", "K", "Place animation bones"),
    ];
}
