using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
#if HOT_RELOAD
using HotAvalonia;
#endif
using VoxForge.App.Services;
using VoxForge.App.ViewModels;
using VoxForge.App.Views;

namespace VoxForge.App;

public partial class App : Application
{
    public override void Initialize()
    {
#if HOT_RELOAD
        this.EnableHotReload();
#endif
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = Compose();

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Composition root: builds the service graph and wires page navigation by hand.
    /// One place, no container — small surface, fully traceable.
    /// </summary>
    private static Window Compose()
    {
        var settings = new SettingsStore();
        var recent = new RecentProjectsStore(max: settings.Current.MaxRecentProjects);
        var projects = new ProjectService();
        var navigation = new NavigationService();

        // The dialog service needs the shell window, which needs the shell view-model,
        // which needs navigation — so resolve the active window lazily.
        Window? shell = null;
        var dialogs = new DialogService(() => shell, settings);

        navigation.Configure(
            welcome: () => new WelcomeViewModel(navigation, recent, projects, dialogs),
            editor: project => new EditorViewModel(project, navigation, projects, dialogs, recent, settings),
            settings: () => new SettingsViewModel(navigation, settings));

        shell = new MainWindow { DataContext = new MainWindowViewModel(navigation) };
        navigation.ToWelcome();
        return shell;
    }
}
