namespace VoxForge.Core.Voxels;

/// <summary>
/// Packing convention for <see cref="VoxelType.Color"/>: a little-endian RGBA8 word
/// (<c>R | G&lt;&lt;8 | B&lt;&lt;16 | A&lt;&lt;24</c>). One place owns the byte order so the palette UI,
/// the mesher, the renderer and the exporters never disagree.
/// </summary>
public static class VoxelColor
{
    public static uint Pack(byte r, byte g, byte b, byte a = 255) =>
        (uint)(r | (g << 8) | (b << 16) | (a << 24));

    public static (byte R, byte G, byte B, byte A) Unpack(uint c) =>
        ((byte)(c & 0xFF), (byte)((c >> 8) & 0xFF), (byte)((c >> 16) & 0xFF), (byte)((c >> 24) & 0xFF));

    public static float R(uint c) => (c & 0xFF) / 255f;

    public static float G(uint c) => ((c >> 8) & 0xFF) / 255f;

    public static float B(uint c) => ((c >> 16) & 0xFF) / 255f;

    public static float A(uint c) => ((c >> 24) & 0xFF) / 255f;
}
