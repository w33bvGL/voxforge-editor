using System.Text.Json;
using FluentAssertions;
using VoxForge.AI.Agent;
using VoxForge.AI.Agent.Tools;
using VoxForge.Core.Voxels;
using Xunit;

namespace VoxForge.AI.Tests;

public class AgentRunnerTests
{
    /// <summary>A provider that replays a fixed script of turns, then repeats the last one.</summary>
    private sealed class ScriptedProvider(IReadOnlyList<AgentTurn> turns) : IAgentProvider
    {
        public int Calls { get; private set; }
        public string DisplayName => "Scripted";

        public Task<AgentTurn> ContinueAsync(AgentRequest request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var turn = turns[Math.Min(Calls, turns.Count - 1)];
            Calls++;
            return Task.FromResult(turn);
        }
    }

    private static JsonElement J(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    private static AgentTurn ToolTurn(string name, string input) =>
        new([new ToolUseBlock(name, name, J(input))], StopReason.ToolUse, default);

    private static AgentRunner NewRunner(IAgentProvider provider, out VoxelWorldEnvironment world, AgentOptions? opts = null)
    {
        world = new VoxelWorldEnvironment(new ChunkMap(), new BuildVolume(16, 16, 16));
        return new AgentRunner(provider, world, ToolRegistry.Default(), "system", opts ?? new AgentOptions());
    }

    [Fact]
    public async Task Runs_tools_then_stops_on_finish()
    {
        var provider = new ScriptedProvider(
        [
            ToolTurn("fill_box", """{ "x1":0,"y1":0,"z1":0,"x2":2,"y2":0,"z2":0,"color":"#FF0000" }"""),
            ToolTurn(FinishTool.ToolName, """{ "summary": "a red bar" }"""),
        ]);
        var runner = NewRunner(provider, out var world);
        var steps = new List<AgentStep>();
        runner.StepCompleted += steps.Add;

        var result = await runner.RunAsync("build a red bar", CancellationToken.None);

        result.Completed.Should().BeTrue();
        result.FinalText.Should().Be("a red bar");
        result.VoxelsWritten.Should().Be(3);
        steps.Should().Contain(s => s.ToolName == "fill_box");

        var command = world.Flush("t");
        command!.AffectedVoxels.Should().Be(3);
    }

    [Fact]
    public async Task Feeds_failures_back_so_the_model_can_recover()
    {
        // First a delete on an empty cell (fails), then build, then finish.
        var provider = new ScriptedProvider(
        [
            ToolTurn("delete_block", "{}"),
            ToolTurn("place_block", """{ "color": "#00FF00" }"""),
            ToolTurn(FinishTool.ToolName, """{ "summary": "done" }"""),
        ]);
        var runner = NewRunner(provider, out _);
        var steps = new List<AgentStep>();
        runner.StepCompleted += steps.Add;

        var result = await runner.RunAsync("go", CancellationToken.None);

        result.Completed.Should().BeTrue();
        steps.Should().Contain(s => s.ToolName == "delete_block" && !s.Result.Ok);
        steps.Should().Contain(s => s.ToolName == "place_block" && s.Result.Ok);
    }

    [Fact]
    public async Task Stops_at_the_step_budget_when_the_model_never_finishes()
    {
        // Provider always asks to move — it never calls finish.
        var provider = new ScriptedProvider([ToolTurn("move", """{ "x":1,"y":1,"z":1 }""")]);
        var runner = NewRunner(provider, out _, new AgentOptions(MaxSteps: 3));

        var result = await runner.RunAsync("loop", CancellationToken.None);

        result.Completed.Should().BeFalse();
        result.Steps.Should().Be(3);
    }

    [Fact]
    public async Task Honors_a_cancelled_token()
    {
        var provider = new ScriptedProvider([ToolTurn("move", """{ "x":1,"y":1,"z":1 }""")]);
        var runner = NewRunner(provider, out _);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await runner.RunAsync("loop", cts.Token);

        result.Completed.Should().BeFalse();
        result.Steps.Should().Be(0);
        provider.Calls.Should().Be(0);
    }
}
