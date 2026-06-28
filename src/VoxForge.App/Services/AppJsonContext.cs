using System.Text.Json.Serialization;
using VoxForge.App.Models;

namespace VoxForge.App.Services;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(List<RecentProject>))]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(ProjectManifest))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class AppJsonContext : JsonSerializerContext;
