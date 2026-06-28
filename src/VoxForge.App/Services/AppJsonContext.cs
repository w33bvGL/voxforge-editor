using System.Text.Json.Serialization;
using VoxForge.App.Models;

namespace VoxForge.App.Services;

/// <summary>
/// Source-generated <see cref="System.Text.Json"/> context. Using the generator keeps
/// JSON reflection-free, which matters for the AOT target called out in DESIGN.md.
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(List<RecentProject>))]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(ProjectManifest))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class AppJsonContext : JsonSerializerContext;
