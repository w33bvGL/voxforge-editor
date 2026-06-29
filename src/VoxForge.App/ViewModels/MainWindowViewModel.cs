using VoxForge.App.Services;

namespace VoxForge.App.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    public MainWindowViewModel(INavigationService navigation) => Navigation = navigation;

    public INavigationService Navigation { get; }

    /// <summary>Parameterless ctor for the XAML designer only.</summary>
    public MainWindowViewModel() : this(new NavigationService())
    {
    }
}
