using System.Globalization;
using System.Windows;

namespace DawatiHub.Desktop;

public static class LocalizationService
{
    public static string Current { get; private set; } = "ar";

    public static event Action? LanguageChanged;

    public static FlowDirection FlowDirection =>
        Current == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public static bool IsArabic => Current == "ar";

    public static void Apply(string language, System.Windows.Application application)
    {
        Current = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ar";

        var dictionary = new ResourceDictionary
        {
            Source = new Uri(
                $"pack://application:,,,/DawatiHub;component/Resources/Strings.{Current}.xaml",
                UriKind.Absolute)
        };

        var merged = application.Resources.MergedDictionaries;
        var existing = merged.FirstOrDefault(d =>
            d.Source is not null &&
            d.Source.OriginalString.Contains("/Strings.", StringComparison.OrdinalIgnoreCase));

        if (existing is null)
        {
            merged.Insert(0, dictionary);
        }
        else
        {
            merged[merged.IndexOf(existing)] = dictionary;
        }

        LanguageChanged?.Invoke();
    }

    public static string Get(string key)
        => System.Windows.Application.Current?.TryFindResource(key) as string ?? key;
}
