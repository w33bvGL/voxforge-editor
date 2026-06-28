using Avalonia.Controls;
using Avalonia.Controls.Templates;
using VoxForge.App.ViewModels;

namespace VoxForge.App;

/// <summary>
/// Resolves a view for a page view-model by convention
/// (<c>…ViewModels.FooViewModel</c> → <c>…Views.FooView</c>), so the shell can host pages
/// purely by data type. Registered as an application-level <see cref="IDataTemplate"/>.
/// </summary>
public sealed class ViewLocator : IDataTemplate
{
    public Control Build(object? data)
    {
        if (data is null)
            return new TextBlock { Text = "No page." };

        var viewName = data.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var viewType = Type.GetType(viewName);

        return viewType is not null
            ? (Control)Activator.CreateInstance(viewType)!
            : new TextBlock { Text = $"View not found: {viewName}" };
    }

    public bool Match(object? data) => data is ViewModelBase;
}
