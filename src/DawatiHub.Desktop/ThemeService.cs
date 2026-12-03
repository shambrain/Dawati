using System.Windows;

namespace DawatiHub.Desktop;

/// <summary>
/// Swaps the UI colour dictionary only. Document writers, page geometry and stored data are
/// never touched by a theme change.
/// </summary>
public static class ThemeService
{
    public static string Current { get; private set; } = "Light";

    public static void Apply(string? theme, System.Windows.Application application)
    {
        Current = string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";

        var dictionary = new ResourceDictionary
        {
            Source = new Uri(
                $"pack://application:,,,/DawatiHub;component/Resources/Theme/{Current}.xaml",
                UriKind.Absolute)
        };

        var merged = application.Resources.MergedDictionaries;
        var existing = merged.FirstOrDefault(d =>
            d.Source is not null &&
            (d.Source.OriginalString.Contains("Resources/Theme/Light.xaml", StringComparison.OrdinalIgnoreCase) ||
             d.Source.OriginalString.Contains("Resources/Theme/Dark.xaml", StringComparison.OrdinalIgnoreCase)));

        if (existing is null)
        {
            merged.Add(dictionary);
        }
        else
        {
            merged[merged.IndexOf(existing)] = dictionary;
        }
    }
}
