using System.Windows;
using LabelDesk.Models;

namespace LabelDesk.Services;

public sealed class ThemeService : IThemeService
{
    public event EventHandler? ThemeChanged;

    public bool IsDark { get; private set; }

    public void Apply(AppSettings settings)
    {
        var dark = settings.ThemeMode switch
        {
            AppThemeMode.Dark => true,
            AppThemeMode.Light => false,
            _ => IsDarkByLocalTime(settings)
        };

        IsDark = dark;
        ApplyDictionaries(dark);
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    public void RefreshFromLocalTime(AppSettings settings)
    {
        if (settings.ThemeMode != AppThemeMode.Auto)
            return;

        var dark = IsDarkByLocalTime(settings);
        if (dark == IsDark)
            return;

        IsDark = dark;
        ApplyDictionaries(dark);
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private static bool IsDarkByLocalTime(AppSettings settings)
    {
        var hour = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.Local).Hour;
        var start = Math.Clamp(settings.AutoThemeLightStartHour, 0, 23);
        var end = Math.Clamp(settings.AutoThemeLightEndHour, 0, 23);
        if (start == end)
            return false;
        if (start < end)
            return hour < start || hour >= end;
        return !(hour >= start || hour < end);
    }

    private static void ApplyDictionaries(bool dark)
    {
        var app = Application.Current;
        if (app is null)
            return;

        var dicts = app.Resources.MergedDictionaries;
        var themeUri = new Uri(dark ? "Themes/Dark.xaml" : "Themes/Light.xaml", UriKind.Relative);
        var sharedUri = new Uri("Themes/Shared.xaml", UriKind.Relative);

        // Swap only the palette dictionary. Reloading Shared.xaml orphans StaticResource
        // styles already held by open windows (nav headers fall back to black Foreground).
        var themeIndex = -1;
        var hasShared = false;
        for (var i = 0; i < dicts.Count; i++)
        {
            var source = dicts[i].Source?.OriginalString ?? string.Empty;
            if (source.EndsWith("Light.xaml", StringComparison.OrdinalIgnoreCase)
                || source.EndsWith("Dark.xaml", StringComparison.OrdinalIgnoreCase))
                themeIndex = i;
            else if (source.EndsWith("Shared.xaml", StringComparison.OrdinalIgnoreCase))
                hasShared = true;
        }

        var themeDict = new ResourceDictionary { Source = themeUri };
        if (themeIndex >= 0)
            dicts[themeIndex] = themeDict;
        else
            dicts.Insert(0, themeDict);

        if (!hasShared)
            dicts.Add(new ResourceDictionary { Source = sharedUri });
    }
}
