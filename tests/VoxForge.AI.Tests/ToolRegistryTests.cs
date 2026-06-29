using System.Text.Json;
using FluentAssertions;
using VoxForge.AI.Agent;
using VoxForge.AI.Agent.Tools;
using VoxForge.Core.Voxels;
using Xunit;

namespace VoxForge.AI.Tests;

public class ToolRegistryTests
{
    private static JsonElement J(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    private static (ToolRegistry Registry, VoxelWorldEnvironment World) Setup()
    {
        var world = new VoxelWorldEnvironment(new ChunkMap(), new BuildVolume(16, 16, 16));
        return (ToolRegistry.Default(), world);
    }

    [Fact]
    public void Unknown_tool_fails_without_throwing()
    {
        var (registry, world) = Setup();
        var result = registry.Dispatch("teleport", J("{}"), world);
        result.Ok.Should().BeFalse();
        result.Message.Should().Contain("unknown tool");
    }

    [Fact]
    public void Move_with_missing_argument_fails_gracefully()
    {
        var (registry, world) = Setup();
        var result = registry.Dispatch("move", J("""{ "x": 1, "y": 2 }"""), world);
        result.Ok.Should().BeFalse();
    }

    [Fact]
    public void Move_then_place_drives_the_world()
    {
        var (registry, world) = Setup();
        registry.Dispatch("move", J("""{ "x": 1, "y": 2, "z": 3 }"""), world).Ok.Should().BeTrue();
        world.Cursor.Should().Be((1, 2, 3));

        var placed = registry.Dispatch("place_block", J("""{ "color": "#33CC88" }"""), world);
        placed.Ok.Should().BeTrue();
        placed.VoxelsAffected.Should().Be(1);
    }

    [Fact]
    public void Place_with_invalid_color_fails()
    {
        var (registry, world) = Setup();
        var result = registry.Dispatch("place_block", J("""{ "color": "not-a-hex" }"""), world);
        result.Ok.Should().BeFalse();
    }

    [Fact]
    public void Finish_returns_the_summary()
    {
        var (registry, world) = Setup();
        var result = registry.Dispatch(FinishTool.ToolName, J("""{ "summary": "a red cube" }"""), world);
        result.Ok.Should().BeTrue();
        result.Message.Should().Be("a red cube");
    }

    [Fact]
    public void Every_default_tool_exposes_a_schema()
    {
        var registry = ToolRegistry.Default();
        registry.Schemas.Should().NotBeEmpty();
        registry.Schemas.Should().OnlyContain(s => !string.IsNullOrWhiteSpace(s.Name));
        registry.Schemas.Select(s => s.Name).Should().Contain(["scan_environment", "fill_box", "finish"]);
    }
}
