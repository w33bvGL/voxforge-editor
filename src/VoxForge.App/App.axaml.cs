using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
#if HOT_RELOAD
using HotAvalonia;
#endif
using VoxForge.App.Localization;
using VoxForge.App.Services;
using VoxForge.App.ViewModels;
using VoxForge.App.ViewModels.Editor;
using VoxForge.App.ViewModels.Settings;
using VoxForge.App.ViewModels.Welcome;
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

    private static Window Compose()
    {
        var settings = new SettingsStore();
        Localizer.Instance.Switch(AppLanguage.FromCode(settings.Current.Language));

        var recent = new RecentProjectsStore(max: settings.Current.MaxRecentProjects);
        var projects = new ProjectService();
        var navigation = new NavigationService();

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
