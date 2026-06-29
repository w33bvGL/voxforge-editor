namespace VoxForge.AI.Agent;

/// <summary>
/// The outcome of a single environment command. This is the agent's feedback loop: the
/// <see cref="Message"/> is fed straight back to the model as a <c>tool_result</c> so it can react
/// (e.g. "cell occupied", "out of bounds") instead of building blind.
/// </summary>
public sealed record CommandResult(bool Ok, string Message, int VoxelsAffected = 0)
{
    public static CommandResult Fail(string message) => new(false, message);

    public static CommandResult Done(string message, int voxelsAffected = 0) =>
        new(true, message, voxelsAffected);
}
