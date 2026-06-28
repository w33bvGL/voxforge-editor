namespace VoxForge.App.Localization;

public sealed record AppLanguage(string Code, string NativeName, string EnglishName)
{
    public static readonly AppLanguage English = new("en", "English", "English");
    public static readonly AppLanguage Russian = new("ru", "Русский", "Russian");
    public static readonly AppLanguage Armenian = new("hy", "Հայերեն", "Armenian");

    public static IReadOnlyList<AppLanguage> All { get; } = [English, Russian, Armenian];

    public static AppLanguage FromCode(string? code) =>
        All.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase))
        ?? English;

    public override string ToString() => NativeName;
}
