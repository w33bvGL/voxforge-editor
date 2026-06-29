using FluentAssertions;
using VoxForge.AI.Agent;
using VoxForge.Core.Commands;
using VoxForge.Core.Voxels;
using Xunit;

namespace VoxForge.AI.Tests;

public class WorldEnvironmentTests
{
    private const uint Red = 0xFF0000FFu; // packed RGBA, opaque red

    private static VoxelWorldEnvironment NewEnv(out ChunkMap map, int size = 16)
    {
        map = new ChunkMap();
        return new VoxelWorldEnvironment(map, new BuildVolume(size, size, size));
    }

    [Fact]
    public void Place_writes_a_voxel_and_rejects_an_occupied_cell()
    {
        var env = NewEnv(out var map);
        env.Move(2, 3, 4).Ok.Should().BeTrue();

        env.Place(Red).Ok.Should().BeTrue();
        map.IsSolid(2, 3, 4).Should().BeTrue();

        env.Place(Red).Ok.Should().BeFalse(); // already occupied
    }

    [Fact]
    public void Move_outside_the_volume_fails_and_keeps_the_cursor()
    {
        var env = NewEnv(out _);
        var before = env.Cursor;

        env.Move(-1, 0, 0).Ok.Should().BeFalse();
        env.Move(16, 0, 0).Ok.Should().BeFalse();
        env.Cursor.Should().Be(before);
    }

    [Fact]
    public void Delete_fails_on_an_empty_cell_and_succeeds_on_a_solid_one()
    {
        var env = NewEnv(out _);
        env.Move(1, 1, 1);
        env.Delete().Ok.Should().BeFalse();

        env.Place(Red);
        env.Delete().Ok.Should().BeTrue();
        env.Delete().Ok.Should().BeFalse();
    }

    [Fact]
    public void FillBox_counts_written_voxels()
    {
        var env = NewEnv(out var map);
        var result = env.FillBox(0, 0, 0, 3, 0, 0, Red);

        result.Ok.Should().BeTrue();
        result.VoxelsAffected.Should().Be(4);
        map.VoxelCount.Should().Be(4);
    }

    [Fact]
    public void FillBox_clips_to_the_volume_and_reports_it()
    {
        var env = NewEnv(out var map, size: 16);
        var result = env.FillBox(14, 0, 0, 17, 0, 0, Red); // x = 16,17 are out of range

        result.Ok.Should().BeTrue();
        result.VoxelsAffected.Should().Be(2);
        result.Message.Should().Contain("clipped");
        map.IsSolid(16, 0, 0).Should().BeFalse();
    }

    [Fact]
    public void Flush_collapses_the_run_into_one_undoable_command()
    {
        var env = NewEnv(out var map);
        env.FillBox(0, 0, 0, 2, 0, 0, Red); // 3 voxels
        env.Move(5, 5, 5);
        env.Place(Red);                      // +1 voxel

        var command = env.Flush("agent build");
        command.Should().NotBeNull();
        command!.AffectedVoxels.Should().Be(4);

        var history = new HistoryStack();
        history.Push(command);
        map.VoxelCount.Should().Be(4);

        history.Undo(map);
        map.VoxelCount.Should().Be(0);
    }

    [Fact]
    public void PaintRegion_recolors_only_solid_cells()
    {
        var env = NewEnv(out var map);
        env.FillBox(0, 0, 0, 1, 0, 0, Red); // two solid cells

        const uint blue = 0xFFFF0000u;
        var result = env.PaintRegion(0, 0, 0, 4, 0, 0, blue);

        result.Ok.Should().BeTrue();
        result.VoxelsAffected.Should().Be(2);
        map.GetVoxel(0, 0, 0).Color.Should().Be(blue);
        map.IsSolid(2, 0, 0).Should().BeFalse(); // air left untouched
    }

    [Fact]
    public void Scan_returns_only_occupied_cells_relative_to_the_cursor()
    {
        var env = NewEnv(out _);
        env.Move(5, 5, 5);
        env.Place(Red);
        env.Move(6, 5, 5);
        env.Place(Red);
        env.Move(5, 5, 5);

        var snap = env.Scan(2);

        snap.Cursor.Should().Be((5, 5, 5));
        snap.SolidCells.Select(c => (c.Dx, c.Dy, c.Dz))
            .Should().BeEquivalentTo(new[] { (0, 0, 0), (1, 0, 0) });
    }
}
