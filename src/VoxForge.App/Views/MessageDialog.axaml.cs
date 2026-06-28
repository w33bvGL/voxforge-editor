using Avalonia.Controls;
using Avalonia.Interactivity;

namespace VoxForge.App.Views;

public partial class MessageDialog : Window
{
    public MessageDialog() => InitializeComponent();

    private void OnOk(object? sender, RoutedEventArgs e) => Close();
}
