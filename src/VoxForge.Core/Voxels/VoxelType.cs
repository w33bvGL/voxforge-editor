using System.Runtime.InteropServices;

namespace VoxForge.Core.Voxels;

[StructLayout(LayoutKind.Sequential, Size = 8)]
public readonly record struct VoxelType(uint Color, byte Material, byte Roughness, byte Metallic)
{
    public static VoxelType Air => default;

    public bool IsAir => Material == Materials.Air;

    public static class Materials
    {
        public const byte Air = 0;
        public const byte Solid = 1;
        public const byte Emissive = 2;
        public const byte Glass = 3;
    }
}
