using Avalonia;

namespace VoxForge.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            // Avalonia blacklists the llvmpipe software GL renderer by default, which leaves the
            // OpenGlControlBase viewport unable to create a GLX context (blank viewport) on machines
            // without hardware GL — WSLg, VMs, RDP/remote sessions. Clearing the blacklist lets the
            // 3D viewport fall back to software OpenGL. Ignored on platforms that don't use X11.
            .With(new X11PlatformOptions { GlxRendererBlacklist = System.Array.Empty<string>() })
            .WithInterFont()
            .LogToTrace();
}
