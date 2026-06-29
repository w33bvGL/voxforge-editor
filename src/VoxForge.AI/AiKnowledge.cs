using System.Reflection;

namespace VoxForge.AI;

/// <summary>
/// The static guideline corpus the model is given on every turn: the editor overview, the
/// build-plan contract, the modeling methodology, and worked recipes. The text lives in the
/// <c>Knowledge/*.md</c> files (embedded resources) so it can be edited as prose without touching
/// code; they are concatenated in filename order (the numeric prefixes define the order).
/// </summary>
public static class AiKnowledge
{
    private const string Marker = ".Knowledge.";

    private static readonly Lazy<string> _all = new(Load);

    /// <summary>All guideline documents concatenated, in numeric-prefix order.</summary>
    public static string All => _all.Value;

    private static string Load()
    {
        var asm = typeof(AiKnowledge).Assembly;
        var names = asm.GetManifestResourceNames()
            .Where(n => n.Contains(Marker, StringComparison.Ordinal) &&
                        n.EndsWith(".md", StringComparison.OrdinalIgnoreCase) &&
                        IsNumberedDoc(n))
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();

        var docs = new List<string>(names.Count);
        foreach (var name in names)
        {
            using var stream = asm.GetManifestResourceStream(name);
            if (stream is null)
                continue;
            using var reader = new StreamReader(stream);
            docs.Add(reader.ReadToEnd().Trim());
        }

        return string.Join("\n\n---\n\n", docs);
    }

    /// <summary>Only the numeric-prefixed guideline docs (01-, 02-, …) belong to the Quick-mode
    /// corpus; other Knowledge files (e.g. the agent brief) are loaded separately.</summary>
    private static bool IsNumberedDoc(string resourceName)
    {
        var i = resourceName.IndexOf(Marker, StringComparison.Ordinal) + Marker.Length;
        return i < resourceName.Length && char.IsDigit(resourceName[i]);
    }
}
