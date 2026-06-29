namespace VoxForge.AI;

/// <summary>
/// Builds the system prompt that turns a chat model into a voxel builder. The bulk is the static
/// guideline corpus in <see cref="AiKnowledge"/> (the <c>Knowledge/*.md</c> files); the tail is a
/// live <see cref="SceneState"/> block so the model knows the real volume size and what is already
/// in the scene.
/// </summary>
public static class AiPrompts
{
    public static string System(SceneState scene) =>
        $"""
        {AiKnowledge.All}

        ---

        {scene.ToPromptBlock()}
        """;
}
