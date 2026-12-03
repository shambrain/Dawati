using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DawatiHub.Tests;

/// <summary>
/// Structural UI checks that do not need a WPF dispatcher: the XAML is treated as XML and the
/// resource dictionaries as data. This protects the nine destinations, the shell accessibility
/// names and the rule that Arabic has a complete translation rather than an English fallback.
/// </summary>
public sealed class UiStructureTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly XNamespace Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void Every_localized_key_exists_in_both_languages_with_a_non_empty_value()
    {
        var english = ReadStrings("en");
        var arabic = ReadStrings("ar");

        Assert.Equal(english.Keys.OrderBy(k => k, StringComparer.Ordinal), arabic.Keys.OrderBy(k => k, StringComparer.Ordinal));
        Assert.All(english, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), $"en:{pair.Key} is empty"));
        Assert.All(arabic, pair => Assert.False(string.IsNullOrWhiteSpace(pair.Value), $"ar:{pair.Key} is empty"));
    }

    [Fact]
    public void Every_key_referenced_by_xaml_or_code_has_a_translation()
    {
        var english = ReadStrings("en");
        var root = RepositoryRoot();

        var files = new[]
        {
            Path.Combine(root, "src", "DawatiHub.Desktop", "MainWindow.xaml"),
            Path.Combine(root, "src", "DawatiHub.Desktop", "LanguageDialog.xaml"),
            Path.Combine(root, "src", "DawatiHub.Desktop", "PreviewWindow.xaml"),
            Path.Combine(root, "src", "DawatiHub.Desktop", "MainWindow.xaml.cs")
        };

        var referenced = new HashSet<string>(StringComparer.Ordinal);

        foreach (var file in files)
        {
            Assert.True(File.Exists(file), file);
            var text = File.ReadAllText(file);

            foreach (Match match in Regex.Matches(text, @"\{DynamicResource\s+([A-Za-z0-9_.]+)\}"))
            {
                referenced.Add(match.Groups[1].Value);
            }

            foreach (Match match in Regex.Matches(text, @"L\(""([^""]+)""\)"))
            {
                referenced.Add(match.Groups[1].Value);
            }

            foreach (Match match in Regex.Matches(text, @"LocalizationService\.Get\(""([^""]+)""\)"))
            {
                referenced.Add(match.Groups[1].Value);
            }
        }

        // Theme brush and icon keys are resources, not localized strings. Read them from the
        // theme dictionaries so a missing translation is not confused with a missing brush.
        var themeDirectory = Path.Combine(root, "src", "DawatiHub.Desktop", "Resources", "Theme");
        foreach (var themeFile in Directory.GetFiles(themeDirectory, "*.xaml"))
        {
            foreach (var element in XDocument.Load(themeFile).Descendants())
            {
                var key = (string?)element.Attribute(Xaml + "Key");
                if (key is not null)
                {
                    referenced.Remove(key);
                }
            }
        }

        Assert.NotEmpty(referenced);

        var missing = referenced.Where(key => !english.ContainsKey(key)).OrderBy(k => k, StringComparer.Ordinal).ToList();
        Assert.True(missing.Count == 0, "Missing localization keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void All_nine_navigation_destinations_are_present_and_accessible_by_name()
    {
        var document = XDocument.Load(Path.Combine(
            RepositoryRoot(), "src", "DawatiHub.Desktop", "MainWindow.xaml"));

        var primary = document.Descendants(Presentation + "RadioButton")
            .Where(e => (string?)e.Attribute("GroupName") == "PrimaryNav")
            .ToList();

        var sub = document.Descendants(Presentation + "RadioButton")
            .Where(e => (string?)e.Attribute("GroupName") == "SubNav")
            .ToList();

        var tabs = document.Descendants(Presentation + "TabItem").ToList();

        Assert.Equal(5, primary.Count);
        Assert.Equal(7, sub.Count);
        Assert.Equal(9, tabs.Count);

        Assert.Equal(
            new[] { "overview", "records", "preparation", "documents", "system" },
            primary.Select(e => (string?)e.Attribute("Tag")).ToArray());

        var subTags = sub
            .Select(e => int.Parse((string)e.Attribute("Tag")!))
            .OrderBy(t => t)
            .ToArray();

        // Home (0) and Documents (6) are primary-only; the seven sub items cover the rest.
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 7, 8 }, subTags);
        Assert.Equal(
            Enumerable.Range(0, 9),
            subTags.Concat(new[] { 0, 6 }).OrderBy(t => t));

        foreach (var item in primary)
        {
            var name = (string?)item.Attribute("AutomationProperties.Name");
            Assert.False(string.IsNullOrWhiteSpace(name), "a primary navigation item has no accessible name");
            Assert.StartsWith("{DynamicResource nav.area.", name, StringComparison.Ordinal);
        }

        foreach (var item in sub)
        {
            var name = (string?)item.Attribute("AutomationProperties.Name");
            Assert.False(string.IsNullOrWhiteSpace(name), "a contextual navigation item has no accessible name");
            Assert.StartsWith("{DynamicResource nav.", name, StringComparison.Ordinal);
        }

        Assert.Contains(
            document.Descendants(Presentation + "Border"),
            e => (string?)e.Attribute(Xaml + "Name") == "SubNavBar");
    }

    [Fact]
    public void No_resource_key_is_defined_twice()
    {
        foreach (var language in new[] { "en", "ar" })
        {
            var path = Path.Combine(
                RepositoryRoot(), "src", "DawatiHub.Desktop", "Resources", $"Strings.{language}.xaml");

            var keys = XDocument.Load(path)
                .Descendants()
                .Where(e => e.Name.LocalName == "String")
                .Select(e => (string?)e.Attribute(Xaml + "Key"))
                .Where(k => k is not null)
                .ToList();

            Assert.Equal(keys.Count, keys.Distinct(StringComparer.Ordinal).Count());
        }
    }

    private static Dictionary<string, string> ReadStrings(string language)
    {
        var path = Path.Combine(
            RepositoryRoot(), "src", "DawatiHub.Desktop", "Resources", $"Strings.{language}.xaml");

        var document = XDocument.Load(path);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var element in document.Descendants().Where(e => e.Name.LocalName == "String"))
        {
            var key = (string?)element.Attribute(Xaml + "Key");
            if (key is not null)
            {
                values[key] = element.Value;
            }
        }

        return values;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "DawatiHub.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("DawatiHub.sln was not found above the test output directory.");
    }
}
