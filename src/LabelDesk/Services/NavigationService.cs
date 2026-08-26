namespace LabelDesk.Services;

public sealed class NavigationService : INavigationService
{
    public event EventHandler<string>? Navigated;

    public string CurrentViewKey { get; private set; } = "Print";

    public void Navigate(string viewKey)
    {
        if (string.IsNullOrWhiteSpace(viewKey))
            return;

        CurrentViewKey = viewKey;
        Navigated?.Invoke(this, viewKey);
    }
}
