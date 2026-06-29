using System.Text;
using VoxForge.Core.Voxels;

namespace VoxForge.AI;

/// <summary>
/// A live snapshot of the editor's current scene, injected into the system prompt so the model
/// builds with awareness of the actual volume size, what is already in the scene, and the user's
/// palette — instead of guessing blind.
/// </summary>
public sealed record SceneState(
    int Width,
    int Height,
    int Depth,
    int VoxelCount,
    (int X, int Y, int Z)? BoundsMin,
    (int X, int Y, int Z)? BoundsMax,
    IReadOnlyList<(string Hex, int Count)> TopColors,
    IReadOnlyList<string> Palette,
    string ActiveColorHex)
{
    /// <summary>How many distinct colors to report from the existing scene.</summary>
    private const int MaxTopColors = 8;

    public bool IsEmpty => VoxelCount == 0;

    /// <summary>Read the current contents out of the live <see cref="ChunkMap"/>.</summary>
    public static SceneState Capture(
        ChunkMap map, int width, int height, int depth,
        IReadOnlyList<string> palette, string activeColorHex)
    {
        var counts = new Dictionary<uint, int>();
        foreach (var (_, chunk) in map.Chunks)
        {
            if (chunk.IsEmpty)
                continue;
            var length = chunk.Indices.Length;
            for (var i = 0; i < length; i++)
            {
                var type = chunk.GetByIndex(i);
                if (type.IsAir)
                    continue;
                counts[type.Color] = counts.GetValueOrDefault(type.Color) + 1;
            }
        }

        var (min, max) = ComputeBounds(map);

        var top = counts
            .OrderByDescending(kv => kv.Value)
            .Take(MaxTopColors)
            .Select(kv => (Hex: ToHex(kv.Key), kv.Value))
            .ToList();

        return new SceneState(width, height, depth, map.VoxelCount, min, max, top, palette, activeColorHex);
    }

    private static ((int, int, int)? Min, (int, int, int)? Max) ComputeBounds(ChunkMap map)
    {
        var b = map.ComputeBounds();
        if (b is null)
            return (null, null);
        var (mn, mx) = b.Value;
        return (((int)mn.X, (int)mn.Y, (int)mn.Z), ((int)mx.X, (int)mx.Y, (int)mx.Z));
    }

    private static string ToHex(uint packed)
    {
        var (r, g, b, _) = VoxelColor.Unpack(packed);
        return $"#{r:X2}{g:X2}{b:X2}";
    }

    /// <summary>The dynamic block appended to the static guidelines on every request.</summary>
    public string ToPromptBlock()
    {
        var cx = Width / 2;
        var cz = Depth / 2;
        var sb = new StringBuilder();
        sb.AppendLine("# CURRENT SESSION (live editor state — build to these exact numbers)");
        sb.AppendLine();
        sb.AppendLine($"- Build volume: {Width} (X) x {Height} (Y) x {Depth} (Z).");
        sb.AppendLine($"- Valid integer coordinates: X 0..{Width - 1}, Y 0..{Height - 1}, Z 0..{Depth - 1}. Out-of-range is clipped.");
        sb.AppendLine($"- Ground is Y=0. Horizontal center is X={cx}, Z={cz}.");
        sb.AppendLine($"- Target size: fill ~60-85% of the volume (roughly {Height * 6 / 10}-{Height * 85 / 100} voxels tall).");
        sb.AppendLine();

        if (IsEmpty)
        {
            sb.AppendLine("- The scene is currently EMPTY. A new build starts from scratch; `clearFirst` is irrelevant (you may leave it false).");
        }
        else
        {
            sb.AppendLine($"- The scene currently contains {VoxelCount:N0} voxels.");
            if (BoundsMin is { } mn && BoundsMax is { } mx)
                sb.AppendLine($"- Existing model occupies the box ({mn.X},{mn.Y},{mn.Z}) to ({mx.X},{mx.Y},{mx.Z}).");
            if (TopColors.Count > 0)
            {
                var list = string.Join(", ", TopColors.Select(c => $"{c.Hex} ({c.Count})"));
                sb.AppendLine($"- Colors already used (most to least): {list}.");
            }
            sb.AppendLine("- To ADD/EDIT, keep `clearFirst: false` and place voxels relative to the box above.");
            sb.AppendLine("- Only set `clearFirst: true` if the user wants to replace/restart the whole model.");
        }

        sb.AppendLine();
        if (Palette.Count > 0)
            sb.AppendLine($"- User's palette (prefer these when they fit): {string.Join(", ", Palette)}.");
        sb.AppendLine($"- The user's currently selected color is {ActiveColorHex}.");
        return sb.ToString().TrimEnd();
    }
}
