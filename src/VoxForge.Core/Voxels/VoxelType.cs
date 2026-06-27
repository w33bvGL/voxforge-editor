using System.Runtime.InteropServices;

namespace VoxForge.Core.Voxels;

/// <summary>
/// A single material entry in a chunk palette.
/// Laid out as exactly 8 bytes so a palette packs tightly and stays cache-friendly
/// (see DESIGN.md → "Хранение воксельных данных").
/// </summary>
[StructLayout(LayoutKind.Sequential, Size = 8)]
public readonly record struct VoxelType(uint Color, byte Material, byte Roughness, byte Metallic)
{
    /// <summary>Empty space. <see cref="Material"/> 0 is reserved for air.</summary>
    public static VoxelType Air => default;

    /// <summary>True when this voxel is empty space and produces no geometry.</summary>
    public bool IsAir => Material == Materials.Air;

    /// <summary>Well-known <see cref="Material"/> ids.</summary>
    public static class Materials
    {
        public const byte Air = 0;
        public const byte Solid = 1;
        public const byte Emissive = 2;
        public const byte Glass = 3;
    }
}
