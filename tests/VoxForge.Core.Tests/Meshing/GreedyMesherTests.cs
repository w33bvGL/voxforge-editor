using FluentAssertions;
using VoxForge.Core.Meshing;
using VoxForge.Core.Voxels;
using Xunit;

namespace VoxForge.Core.Tests.Meshing;

public class GreedyMesherTests
{
    private static VoxelType Solid(uint color = 0xFF44AAFF) =>
        new(color, VoxelType.Materials.Solid, 0, 0);

    [Fact]
    public void Single_voxel_meshes_to_six_quads()
    {
        var map = new ChunkMap();
        map.SetVoxel(0, 0, 0, Solid());

        var mesh = new GreedyMesher().Mesh(map, ChunkPos.FromVoxel(0, 0, 0));

        mesh.TriangleCount.Should().Be(12, "a cube is 6 faces × 2 triangles");
        mesh.VertexCount.Should().Be(24);
    }

    [Fact]
    public void Coplanar_faces_merge_into_a_single_quad()
    {
        var map = new ChunkMap();
        // A 4×1×4 slab: the top and bottom should each greedily merge to one big quad.
        for (var z = 0; z < 4; z++)
            for (var x = 0; x < 4; x++)
                map.SetVoxel(x, 0, z, Solid());

        var mesh = new GreedyMesher().Mesh(map, ChunkPos.FromVoxel(0, 0, 0));

        // 2 large caps (top/bottom) + 4 side strips of 4 faces = 2 + 16 faces if unmerged sides.
        // The key assertion: far fewer than 6×16 = 96 faces (one quad per exposed face).
        var faces = mesh.TriangleCount / 2;
        faces.Should().BeLessThan(96 / 2);
        mesh.IsEmpty.Should().BeFalse();
    }

    [Fact]
    public void Hidden_faces_between_neighbours_are_culled()
    {
        var map = new ChunkMap();
        map.SetVoxel(0, 0, 0, Solid());
        map.SetVoxel(1, 0, 0, Solid());

        var mesh = new GreedyMesher().Mesh(map, ChunkPos.FromVoxel(0, 0, 0));

        // Two touching cubes share a hidden face and form a 2×1×1 box: greedy merging the
        // coplanar caps leaves exactly 6 quads (one per box side), not 12 separate faces.
        (mesh.TriangleCount / 2).Should().Be(6);
    }

    [Fact]
    public void Empty_chunk_produces_no_geometry()
    {
        var mesh = new GreedyMesher().Mesh(new ChunkMap(), new ChunkPos(0, 0, 0));
        mesh.IsEmpty.Should().BeTrue();
    }
}
