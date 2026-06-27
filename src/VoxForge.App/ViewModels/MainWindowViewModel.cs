using System.Reflection;
using VoxForge.Render;

namespace VoxForge.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    public string Greeting => "Hello, VoxForge 👋";

    public string Subtitle => "Кросс-платформенный воксельный редактор";

    public string Version =>
        $"v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0"}";

    public string Backend => RendererInfo.Backend;
}
