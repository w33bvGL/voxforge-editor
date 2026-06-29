namespace VoxForge.App.Services;

public static class AppPaths
{
    public static string DataDirectory { get; } = CreateDataDirectory();

    public static string RecentProjectsFile { get; } =
        Path.Combine(DataDirectory, "recent.json");

    public static string SettingsFile { get; } =
        Path.Combine(DataDirectory, "settings.json");

    private static string CreateDataDirectory()
    {
        var root = Environment.GetFolderPath(
            Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolderOption.Create);
        var dir = Path.Combine(root, "VoxForge");
        Directory.CreateDirectory(dir);
        return dir;
    }
}
