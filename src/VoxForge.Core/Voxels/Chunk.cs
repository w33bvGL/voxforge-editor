namespace VoxForge.Core.Voxels;

/// <summary>Raised when a chunk needs a 257th distinct voxel type and can't make room.</summary>
public sealed class PaletteFullException() : Exception("Chunk palette is limited to 256 distinct voxel types.");

/// <summary>
/// A 32×32×32 block of voxels — the unit of storage and meshing (DESIGN.md → "Хранение").
/// Stored as a palette of up to 256 distinct <see cref="VoxelType"/>s plus one index byte per
/// cell, so a fully painted chunk costs ~32 KB regardless of how rich the materials are, and an
/// empty chunk isn't allocated at all by the owning <see cref="ChunkMap"/>.
/// </summary>
/// <remarks>
/// 32³ is deliberate: the index array fits L2 cache, and a row of 32 cells is one machine word —
/// which the binary greedy mesher exploits later. Index 0 is always <see cref="VoxelType.Air"/>.
/// </remarks>
public sealed class Chunk
{
    public const int Size = 32;
    public const int SizeLog2 = 5;
    public const int SizeMask = Size - 1;
    public const int Volume = Size * Size * Size;

    private readonly List<VoxelType> _palette = [VoxelType.Air];
    private readonly Dictionary<VoxelType, byte> _lookup = new() { [VoxelType.Air] = 0 };
    private readonly byte[] _indices = new byte[Volume];
    private int _solidCount;

    /// <summary>Bumped on every mutation so renderers/meshers can detect a stale cache cheaply.</summary>
    public long Version { get; private set; }

    /// <summary>Number of non-air voxels. An <see cref="IsEmpty"/> chunk can be dropped from the map.</summary>
    public int SolidCount => _solidCount;

    public bool IsEmpty => _solidCount == 0;

    /// <summary>The palette, index-aligned with <see cref="Indices"/>. Index 0 is air.</summary>
    public IReadOnlyList<VoxelType> Palette => _palette;

    /// <summary>Per-cell palette indices, addressed via <see cref="LocalIndex"/>.</summary>
    public ReadOnlySpan<byte> Indices => _indices;

    /// <summary>Flat array offset for a local coordinate. X is contiguous (fastest-varying).</summary>
    public static int LocalIndex(int x, int y, int z) => x | (z << SizeLog2) | (y << (SizeLog2 * 2));

    public VoxelType Get(int x, int y, int z) => _palette[_indices[LocalIndex(x, y, z)]];

    public VoxelType GetByIndex(int localIndex) => _palette[_indices[localIndex]];

    /// <summary>Writes a voxel and returns the value it replaced. No-op (returns same) if unchanged.</summary>
    public VoxelType Set(int x, int y, int z, VoxelType type)
    {
        var cell = LocalIndex(x, y, z);
        var previous = _palette[_indices[cell]];
        if (previous == type)
            return previous;

        if (previous.IsAir) _solidCount++;
        else if (type.IsAir) _solidCount--;

        _indices[cell] = ResolveIndex(type);
        Version++;
        return previous;
    }

    private byte ResolveIndex(VoxelType type)
    {
        if (_lookup.TryGetValue(type, out var existing))
            return existing;

        if (_palette.Count >= 256)
        {
            Compact();
            if (_lookup.TryGetValue(type, out existing))
                return existing;
            if (_palette.Count >= 256)
                throw new PaletteFullException();
        }

        var index = (byte)_palette.Count;
        _palette.Add(type);
        _lookup[type] = index;
        return index;
    }

    /// <summary>Drops palette entries no cell references and renumbers the rest. Rarely needed.</summary>
    public void Compact()
    {
        Span<int> remap = stackalloc int[_palette.Count];
        remap.Fill(-1);
        remap[0] = 0; // air stays at slot 0

        var newPalette = new List<VoxelType> { VoxelType.Air };
        foreach (var oldIndex in _indices)
        {
            if (remap[oldIndex] < 0)
            {
                remap[oldIndex] = newPalette.Count;
                newPalette.Add(_palette[oldIndex]);
            }
        }

        for (var i = 0; i < _indices.Length; i++)
            _indices[i] = (byte)remap[_indices[i]];

        _palette.Clear();
        _palette.AddRange(newPalette);
        _lookup.Clear();
        for (var i = 0; i < _palette.Count; i++)
            _lookup[_palette[i]] = (byte)i;
    }

    public Chunk Clone()
    {
        var copy = new Chunk();
        Array.Copy(_indices, copy._indices, _indices.Length);
        copy._palette.Clear();
        copy._palette.AddRange(_palette);
        copy._lookup.Clear();
        foreach (var (type, index) in _lookup)
            copy._lookup[type] = index;
        copy._solidCount = _solidCount;
        copy.Version = Version;
        return copy;
    }
}
