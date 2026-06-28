using FluentAssertions;
using VoxForge.Core.Voxels;
using Xunit;

namespace VoxForge.Core.Tests.Voxels;

public class ChunkMapTests
{
    private static VoxelType Solid(uint color = 0xFF3366FF) =>
        new(color, VoxelType.Materials.Solid, 200, 0);

    [Fact]
    public void Set_and_get_round_trips_across_chunk_boundaries()
    {
        var map = new ChunkMap();
        var v = Solid();

        // Pick coords that straddle chunk seams, including negatives.
        (int X, int Y, int Z)[] points = [(0, 0, 0), (31, 31, 31), (32, 0, 0), (-1, -1, -1), (100, -64, 5)];
        foreach (var p in points)
            map.SetVoxel(p.X, p.Y, p.Z, v);

        foreach (var p in points)
            map.GetVoxel(p.X, p.Y, p.Z).Should().Be(v);
        map.VoxelCount.Should().Be(points.Length);
    }

    [Fact]
    public void Clearing_a_voxel_drops_empty_chunks_and_count()
    {
        var map = new ChunkMap();
        map.SetVoxel(5, 5, 5, Solid());
        map.Chunks.Should().ContainKey(ChunkPos.FromVoxel(5, 5, 5));

        map.SetVoxel(5, 5, 5, VoxelType.Air);

        map.VoxelCount.Should().Be(0);
        map.Chunks.Should().BeEmpty("empty chunks are not kept");
    }

    [Fact]
    public void Editing_a_seam_voxel_marks_the_neighbour_chunk_dirty()
    {
        var map = new ChunkMap();
        map.ClearDirty();

        map.SetVoxel(0, 0, 0, Solid()); // local (0,0,0): touches -X, -Y, -Z neighbours

        map.DirtyChunks.Should().Contain(new ChunkPos(0, 0, 0));
        map.DirtyChunks.Should().Contain(new ChunkPos(-1, 0, 0));
        map.DirtyChunks.Should().Contain(new ChunkPos(0, -1, 0));
        map.DirtyChunks.Should().Contain(new ChunkPos(0, 0, -1));
    }

    [Fact]
    public void ComputeBounds_is_tight_and_exclusive_on_max()
    {
        var map = new ChunkMap();
        map.SetVoxel(2, 3, 4, Solid());
        map.SetVoxel(40, 3, 4, Solid());

        var bounds = map.ComputeBounds();

        bounds.Should().NotBeNull();
        bounds!.Value.Min.X.Should().Be(2);
        bounds.Value.Max.X.Should().Be(41); // exclusive: last voxel at x=40 spans [40,41)
    }

    [Fact]
    public void Chunk_palette_compacts_when_full()
    {
        var chunk = new Chunk();
        // Fill 256 distinct colours, then overwrite them all with one colour and add a new one.
        for (var i = 0; i < 255; i++)
            chunk.Set(i % 32, i / 32, 0, new VoxelType((uint)(0xFF000000 | (uint)i), VoxelType.Materials.Solid, 0, 0));

        var act = () =>
        {
            for (var i = 0; i < 255; i++)
                chunk.Set(i % 32, i / 32, 0, VoxelType.Air);
            chunk.Set(0, 0, 1, Solid(0xFFABCDEF)); // forces a compaction rather than overflow
        };

        act.Should().NotThrow();
        chunk.Get(0, 0, 1).Color.Should().Be(0xFFABCDEF);
    }
}
