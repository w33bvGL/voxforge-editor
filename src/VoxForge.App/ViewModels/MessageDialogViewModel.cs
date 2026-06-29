namespace VoxForge.App.ViewModels;

public sealed class MessageDialogViewModel(string title, string message) : ViewModelBase
{
    public string Title { get; } = title;

    public string Message { get; } = message;
}
