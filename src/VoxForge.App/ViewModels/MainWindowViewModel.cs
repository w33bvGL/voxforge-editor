using VoxForge.App.Services;

namespace VoxForge.App.ViewModels;

/// <summary>
/// Root view-model for the shell window. It owns nothing but the navigation surface;
/// the visible page lives in <see cref="INavigationService.Current"/>.
/// </summary>
public sealed class MainWindowViewModel : ViewModelBase
{
    public MainWindowViewModel(INavigationService navigation) => Navigation = navigation;

    public INavigationService Navigation { get; }

    /// <summary>Parameterless ctor for the XAML designer only.</summary>
    public MainWindowViewModel() : this(new NavigationService())
    {
    }
}
