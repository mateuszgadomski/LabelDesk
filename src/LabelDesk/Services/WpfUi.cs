using System.Windows;

namespace LabelDesk.Services;

/// <summary>Marshals WPF-dependent work onto the UI dispatcher when needed.</summary>
public static class WpfUi
{
    public static T Invoke<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
            return action();

        return dispatcher.Invoke(action);
    }
}
