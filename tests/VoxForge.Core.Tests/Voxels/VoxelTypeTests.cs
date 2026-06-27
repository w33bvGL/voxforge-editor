using System.Runtime.InteropServices;
using FluentAssertions;
using VoxForge.Core.Voxels;
using Xunit;

namespace VoxForge.Core.Tests.Voxels;

public class VoxelTypeTests
{
    [Fact]
    public void VoxelType_is_eight_bytes()
    {
        // The palette layout in DESIGN.md depends on this being exactly 8 bytes.
        Marshal.SizeOf<VoxelType>().Should().Be(8);
    }

    [Fact]
    public void Air_is_empty()
    {
        VoxelType.Air.IsAir.Should().BeTrue();
        VoxelType.Air.Material.Should().Be(VoxelType.Materials.Air);
    }

    [Fact]
    public void Solid_voxel_is_not_air()
    {
        var stone = new VoxelType(Color: 0xFF808080, Material: VoxelType.Materials.Solid, Roughness: 200, Metallic: 0);

        stone.IsAir.Should().BeFalse();
        stone.Color.Should().Be(0xFF808080);
    }
}
