namespace VoxForge.App.ViewModels;

/// <summary>Backs the small modal used for errors and not-yet-implemented notices.</summary>
public sealed class MessageDialogViewModel(string title, string message) : ViewModelBase
{
    public string Title { get; } = title;

    public string Message { get; } = message;
}
