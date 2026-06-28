using FluentAssertions;
using VoxForge.Core.Commands;
using VoxForge.Core.Voxels;
using Xunit;

namespace VoxForge.Core.Tests.Commands;

public class HistoryStackTests
{
    private static VoxelType Red() => new(0xFF0000FF, VoxelType.Materials.Solid, 0, 0);

    [Fact]
    public void Edit_session_commits_one_command_for_a_whole_stroke()
    {
        var map = new ChunkMap();
        var session = new EditSession(map);
        session.Set(0, 0, 0, Red());
        session.Set(1, 0, 0, Red());
        session.Set(1, 0, 0, Red()); // repeated cell, same value

        var command = session.Commit("Paint");

        command.Should().BeOfType<BatchSetCommand>();
        command!.AffectedVoxels.Should().Be(2);
    }

    [Fact]
    public void Undo_then_redo_restores_state()
    {
        var map = new ChunkMap();
        var history = new HistoryStack();
        var session = new EditSession(map);
        session.Set(3, 4, 5, Red());
        history.Push(session.Commit("Paint")!);

        map.IsSolid(3, 4, 5).Should().BeTrue();

        history.Undo(map);
        map.IsSolid(3, 4, 5).Should().BeFalse();
        history.CanRedo.Should().BeTrue();

        history.Redo(map);
        map.GetVoxel(3, 4, 5).Should().Be(Red());
    }

    [Fact]
    public void New_edit_clears_the_redo_branch()
    {
        var map = new ChunkMap();
        var history = new HistoryStack();

        history.Execute(new SetVoxelCommand(new VoxelEdit(0, 0, 0, VoxelType.Air, Red())), map);
        history.Undo(map);
        history.CanRedo.Should().BeTrue();

        history.Execute(new SetVoxelCommand(new VoxelEdit(1, 1, 1, VoxelType.Air, Red())), map);

        history.CanRedo.Should().BeFalse();
    }

    [Fact]
    public void History_is_bounded_by_capacity()
    {
        var map = new ChunkMap();
        var history = new HistoryStack(capacity: 3);
        for (var i = 0; i < 10; i++)
            history.Execute(new SetVoxelCommand(new VoxelEdit(i, 0, 0, VoxelType.Air, Red())), map);

        var undone = 0;
        while (history.CanUndo)
        {
            history.Undo(map);
            undone++;
        }
        undone.Should().Be(3, "older steps past the capacity are evicted");
    }
}
