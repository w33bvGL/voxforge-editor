using System.Numerics;
using FluentAssertions;
using VoxForge.Core.Voxels;
using Xunit;

namespace VoxForge.Core.Tests.Voxels;

public class VoxelRaycastTests
{
    private static VoxelType Solid() => new(0xFFFFFFFF, VoxelType.Materials.Solid, 0, 0);

    [Fact]
    public void Ray_hits_the_nearest_voxel_and_reports_the_entry_face()
    {
        var map = new ChunkMap();
        map.SetVoxel(5, 0, 0, Solid());

        // Shoot from -X toward +X along the row y=z=0.5 (centre of the voxel column).
        var hit = VoxelRaycast.Cast(new Vector3(-1, 0.5f, 0.5f), Vector3.UnitX, 32f, map);

        hit.Hit.Should().BeTrue();
        hit.Voxel.Should().Be((5, 0, 0));
        hit.Normal.Should().Be((-1, 0, 0), "the ray entered through the -X face");
        hit.Placement.Should().Be((4, 0, 0), "paint goes into the empty neighbour on the hit face");
    }

    [Fact]
    public void Ray_into_empty_space_misses()
    {
        var map = new ChunkMap();
        var hit = VoxelRaycast.Cast(new Vector3(-1, 0.5f, 0.5f), Vector3.UnitX, 32f, map);
        hit.Hit.Should().BeFalse();
    }

    [Fact]
    public void Ray_starting_inside_a_voxel_reports_a_zero_normal()
    {
        var map = new ChunkMap();
        map.SetVoxel(0, 0, 0, Solid());

        var hit = VoxelRaycast.Cast(new Vector3(0.5f, 0.5f, 0.5f), Vector3.UnitX, 8f, map);

        hit.Hit.Should().BeTrue();
        hit.Voxel.Should().Be((0, 0, 0));
        hit.Normal.Should().Be((0, 0, 0));
    }
}
