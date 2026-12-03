using System.Text;
using DawatiHub.Infrastructure;
using Microsoft.Data.Sqlite;

namespace DawatiHub.Tests;

public sealed class ImporterTests
{
    static ImporterTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public void ParseLine_handles_double_quotes_escaped_quotes_commas_and_backslash_escapes()
    {
        var fields = LegacyCsvImporter.ParseLine("\"1\",\"أحمد, علي\",\"سعيد \"\"الجديد\"\"\",\"سطر\\nثان\"");

        Assert.Equal(new[] { "1", "أحمد, علي", "سعيد \"الجديد\"", "سطر\nثان" }, fields);
    }

    [Fact]
    public void ParseLine_preserves_trailing_spaces_inside_quotes()
    {
        var fields = LegacyCsvImporter.ParseLine("\"أحمد  \",\"x\"");

        Assert.Equal("أحمد  ", fields[0]);
    }

    [Fact]
    public async Task Import_preserves_exact_strings_dates_and_flags_and_stages_every_row()
    {
        await using var test = await TestStore.CreateAsync();
        var files = WriteFixture(test.Folder, Encoding.GetEncoding("windows-1256"));

        var importer = new LegacyCsvImporter(test.Store);
        var report = await importer.ImportAsync(new LegacyImportOptions(
            files.Category, files.Family, files.Name, "synthetic-cp1256"));

        Assert.Equal(2, report.SourceCategories);
        Assert.Equal(3, report.SourceFamilies);
        Assert.Equal(4, report.SourceNames);
        Assert.Equal(2, report.InsertedCategories);
        Assert.Equal(3, report.InsertedFamilies);
        Assert.Equal(3, report.InsertedNames);
        Assert.Equal(1, report.OrphanNames);

        var category = (await test.Store.FindCategoryByCodeAsync("أ"))!;
        var family = (await test.Store.FindFamilyByCodeAsync(category.Id, "عائلة النور"))!;
        Assert.Equal(1, family.Serial);
        Assert.Equal("مصدر ", family.IntroducedBy);
        Assert.Equal("بمعرفة ", family.RecommendedBy);
        Assert.Equal(new DateOnly(2024, 1, 2), family.IntroducedOn);

        var names = await test.Store.GetNamesAsync(family.Id, includeArchived: true);
        var ahmed = names.Single(n => n.FullName == "أحمد محمد علي  ");
        Assert.Equal("أحمد محمد علي  ", ahmed.FullName);
        Assert.Equal("أحمد", ahmed.Part1);
        Assert.Equal("محمد ", ahmed.Part2);
        Assert.Equal("علي", ahmed.Part3);
        Assert.Equal("السيد/ ", ahmed.HonorificPrefix);
        Assert.Equal("المحترم", ahmed.HonorificSuffix);
        Assert.True(ahmed.IsSelected);
        Assert.Equal("أ|عائلة النور|أحمد محمد علي  ", ahmed.LegacyKey);

        var quoted = names.Single(n => n.FullName == "سعيد \"الجديد\"");
        Assert.Equal("سعيد \"الجديد\"", quoted.FullName);
        Assert.False(quoted.IsSelected);

        var secondCategory = (await test.Store.FindCategoryByCodeAsync("ب"))!;
        var secondFamily = (await test.Store.FindFamilyByCodeAsync(secondCategory.Id, "عائلة"))!;
        Assert.Null(secondFamily.IntroducedOn);
        Assert.Equal(3, secondFamily.Serial);

        await using var connection = new SqliteConnection($"Data Source={test.DatabasePath};Pooling=False");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM legacy_rows;";
        var staged = Convert.ToInt64(await command.ExecuteScalarAsync());
        Assert.Equal(9, staged);

        var audit = await test.Store.GetAuditAsync();
        var importEntry = Assert.Single(audit, a => a.Action == "import.complete");
        Assert.Contains("2 categories", importEntry.Summary);
        Assert.DoesNotContain("أحمد", importEntry.Summary);
    }

    [Fact]
    public async Task Import_is_idempotent_and_never_duplicates_rows()
    {
        await using var test = await TestStore.CreateAsync();
        var files = WriteFixture(test.Folder, new UTF8Encoding(false));
        var importer = new LegacyCsvImporter(test.Store);

        var first = await importer.ImportAsync(new LegacyImportOptions(
            files.Category, files.Family, files.Name, "synthetic-utf8"));
        var second = await importer.ImportAsync(new LegacyImportOptions(
            files.Category, files.Family, files.Name, "synthetic-utf8"));

        Assert.Equal(3, first.InsertedNames);
        Assert.Equal(0, second.InsertedNames);
        Assert.Equal(3, second.SkippedNames);
        Assert.Equal(0, second.InsertedFamilies);
        Assert.Equal(3, second.SkippedFamilies);

        var stats = await test.Store.GetStatisticsAsync();
        Assert.Equal(2, stats.Categories);
        Assert.Equal(3, stats.Families);
        Assert.Equal(3, stats.Names);
    }

    [Fact]
    public void Legacy_date_parser_accepts_the_unload_form_and_iso_dates()
    {
        Assert.Equal(new DateOnly(1988, 10, 8), LegacyDateParser.Parse("1988/oct/08 00:00"));
        Assert.Equal(new DateOnly(2025, 3, 27), LegacyDateParser.Parse("2025-03-27"));
        Assert.Null(LegacyDateParser.Parse(string.Empty));
        Assert.Null(LegacyDateParser.Parse("not a date"));
    }

    private static (string Category, string Family, string Name) WriteFixture(string folder, Encoding encoding)
    {
        var category = Path.Combine(folder, "catg.csv");
        var family = Path.Combine(folder, "subcatg.csv");
        var name = Path.Combine(folder, "name.csv");

        Write(category, encoding,
            "\"ctg\",\"mark\"",
            "\"أ\",\"0\"",
            "\"ب\",\"0\"");

        Write(family, encoding,
            "\"sn\",\"ctg\",\"s_ctg\",\"intro_by\",\"recom_by\",\"intro_dt\",\"mark\"",
            "\"1\",\"أ\",\"عائلة النور\",\"مصدر \",\"بمعرفة \",\"2024/jan/02 00:00\",\"0\"",
            "\"2\",\"أ\",\"عائلة الأمل\",\"\",\"\",\"2020/dec/31 00:00\",\"1\"",
            "\"3\",\"ب\",\"عائلة\",\"مصدر\",\"\",\"\",\"0\"");

        Write(name, encoding,
            "\"ctg\",\"s_ctg\",\"full_name\",\"name_1\",\"name_2\",\"name_3\",\"name_4\",\"name_5\",\"mr\",\"last_word\",\"mark\"",
            "\"أ\",\"عائلة النور\",\"أحمد محمد علي  \",\"أحمد\",\"محمد \",\"علي\",\"\",\"\",\"السيد/ \",\"المحترم\",\"1\"",
            "\"أ\",\"عائلة النور\",\"سعيد \"\"الجديد\"\"\",\"سعيد\",\"\"\"الجديد\"\"\",\"\",\"\",\"\",\"السيد/ \",\"المحترم\",\"0\"",
            "\"أ\",\"عائلة مفقودة\",\"اسم يتيم\",\"اسم\",\"\",\"\",\"\",\"\",\"السيد/ \",\"المحترم\",\"0\"",
            "\"ب\",\"عائلة\",\"ليلى\",\"ليلى\",\"\",\"\",\"\",\"\",\"السيدة/ \",\"المحترمة\",\"1\"");

        return (category, family, name);
    }

    private static void Write(string path, Encoding encoding, params string[] lines)
        => File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", encoding);
}
