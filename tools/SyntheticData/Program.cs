using DawatiHub.Domain;
using DawatiHub.Infrastructure;

namespace DawatiHub.SyntheticData;

/// <summary>
/// Creates a disposable SQLite database filled with synthetic Arabic, English and mixed names.
/// It exists so Phase 4 screenshots and UI checks never use a real invitation record.
///
/// Usage: SyntheticData &lt;database-path&gt; [--force]
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("usage: SyntheticData <database-path> [--force]");
            return 2;
        }

        var path = Path.GetFullPath(args[0]);
        var force = args.Skip(1).Any(a => a.Equals("--force", StringComparison.OrdinalIgnoreCase));

        if (File.Exists(path))
        {
            if (!force)
            {
                Console.Error.WriteLine($"refusing to overwrite '{path}' without --force");
                return 3;
            }

            File.Delete(path);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var store = new SqliteDataStore(path);
        await store.InitializeAsync();

        var categories = new[]
        {
            SeedCategory("FAM", "العائلة"),
            SeedCategory("MIS", "متفرقات"),
            SeedCategory("FRD", "أصدقاء")
        };

        foreach (var category in categories)
        {
            await store.InsertCategoryAsync(category);
        }

        var categoryByCode = categories.ToDictionary(c => c.Code, StringComparer.Ordinal);

        var familySeeds = new (string Category, string Code, double Serial, string? IntroducedBy, string? RecommendedBy, DateOnly? Date)[]
        {
            ("FAM", "الراشد", 1, "أحمد الراشد", "محمد العلي", new DateOnly(2025, 2, 14)),
            ("FAM", "Al-Mansouri", 2, "Khalid Al-Mansouri", "Omar Al-Salem", new DateOnly(2025, 3, 2)),
            ("FAM", "الحربي", 3, "سعود الحربي", "عبدالله الشمري", new DateOnly(2025, 3, 18)),
            ("FAM", "Al-Qahtani", 4, "Faisal Al-Qahtani", "Salem Al-Dosari", new DateOnly(2025, 4, 9)),
            ("FAM", "بن علي", 5, "علي بن علي", "حسن الموسى", new DateOnly(2025, 5, 1)),
            ("FAM", "الشمري", 6, "ماجد الشمري", "تركي العنزي", new DateOnly(2025, 6, 12)),
            ("MIS", "Smith", 7, "John Smith", "Mary Smith", new DateOnly(2025, 7, 3)),
            ("MIS", "مجموعة الاختبار الطويلة", 8, "فريق الاختبار", "قسم الجودة", new DateOnly(2025, 8, 20)),
            ("FRD", "Al-Sabah", 9, "Yousef Al-Sabah", "Noor Al-Ahmad", new DateOnly(2025, 9, 5)),
            ("FRD", "عائلة عبد الرحمن بن محمد", 10, "عبد الرحمن بن محمد", "سلمان بن عبدالعزيز", new DateOnly(2025, 10, 1))
        };

        var families = new List<Family>();
        foreach (var seed in familySeeds)
        {
            var family = new Family
            {
                CategoryId = categoryByCode[seed.Category].Id,
                Code = seed.Code,
                SearchKey = ArabicText.NormalizeForSearch(seed.Code),
                Serial = seed.Serial,
                IntroducedBy = seed.IntroducedBy,
                RecommendedBy = seed.RecommendedBy,
                IntroducedOn = seed.Date,
                LegacyKey = seed.Category + "|" + seed.Code
            };

            await store.InsertFamilyAsync(family);
            families.Add(family);
        }

        var familyByKey = families.ToDictionary(
            f => categoryByCode.Values.First(c => c.Id == f.CategoryId).Code + "|" + f.Code,
            StringComparer.Ordinal);

        var nameSeeds = new (string Category, string Family, string[] Parts, string Prefix, string Suffix, bool Selected, bool Archived)[]
        {
            ("FAM", "الراشد", new[] { "أحمد", "محمد", "الراشد" }, "السيد", "المحترم", true, false),
            ("FAM", "الراشد", new[] { "مريم", "بنت", "علي", "الراشد" }, "السيدة", "المحترمة", true, false),
            ("FAM", "الراشد", new[] { "عبدالرحمن", "بن", "محمد", "بن", "عبدالله" }, "الشيخ", "المحترم", true, false),
            ("FAM", "الراشد", new[] { "نورة", "بنت", "سعود" }, "السيدة", "المحترمة", false, false),
            ("FAM", "Al-Mansouri", new[] { "Khalid", "Al-Mansouri" }, "Mr.", "Esq.", true, false),
            ("FAM", "Al-Mansouri", new[] { "Sarah", "Jane", "Al-Mansouri" }, "Dr.", "PhD", true, false),
            ("FAM", "Al-Mansouri", new[] { "Ahmad", "محمد", "Al-Mansouri" }, "Mr.", "المحترم", false, false),
            ("FAM", "الحربي", new[] { "سعود", "بن", "ماجد", "الحربي" }, "السيد", "المحترم", true, false),
            ("FAM", "الحربي", new[] { "هند", "بنت", "سلمان" }, "السيدة", "المحترمة", false, false),
            ("FAM", "Al-Qahtani", new[] { "Faisal", "Al-Qahtani" }, "Mr.", "Esq.", true, false),
            ("FAM", "Al-Qahtani", new[] { "Layla", "Al-Qahtani" }, "Ms.", "MBA", false, false),
            ("FAM", "بن علي", new[] { "علي", "بن", "حسن", "بن", "علي" }, "السيد", "المحترم", true, false),
            ("FAM", "بن علي", new[] { "زينب", "بنت", "علي" }, "السيدة", "المحترمة", false, false),
            ("FAM", "الشمري", new[] { "ماجد", "الشمري" }, "السيد", "المحترم", false, true),
            ("MIS", "Smith", new[] { "John", "Michael", "Smith" }, "Mr.", "Esq.", true, false),
            ("MIS", "Smith", new[] { "Mary", "Elizabeth", "Smith" }, "Mrs.", "PhD", false, false),
            ("MIS", "Smith", new[] { "James", "Smith" }, "Mr.", "", false, false),
            ("MIS", "مجموعة الاختبار الطويلة", new[] { "عبدالرحمن", "بن", "محمد", "بن", "عبدالله" }, "الشيخ", "المحترم", false, false),
            ("MIS", "مجموعة الاختبار الطويلة", new[] { "Test", "Family", "Member" }, "Mr.", "QA", false, false),
            ("FRD", "Al-Sabah", new[] { "Yousef", "Al-Sabah" }, "Mr.", "Esq.", true, false),
            ("FRD", "Al-Sabah", new[] { "Noor", "Al-Ahmad" }, "Ms.", "MBA", false, false),
            ("FRD", "عائلة عبد الرحمن بن محمد", new[] { "سلمان", "بن", "عبدالرحمن", "بن", "محمد" }, "الشيخ", "المحترم", true, false),
            ("FRD", "عائلة عبد الرحمن بن محمد", new[] { "لمى", "بنت", "سلمان" }, "السيدة", "المحترمة", false, false)
        };

        var inserted = 0;
        foreach (var seed in nameSeeds)
        {
            var family = familyByKey[seed.Category + "|" + seed.Family];
            var parts = seed.Parts;
            var fullName = string.Join(" ", parts);

            var record = new NameRecord
            {
                FamilyId = family.Id,
                FullName = fullName,
                Part1 = parts.ElementAtOrDefault(0),
                Part2 = parts.ElementAtOrDefault(1),
                Part3 = parts.ElementAtOrDefault(2),
                Part4 = parts.ElementAtOrDefault(3),
                Part5 = parts.ElementAtOrDefault(4),
                HonorificPrefix = seed.Prefix,
                HonorificSuffix = seed.Suffix,
                SearchKey = ArabicText.NormalizeForSearch(string.Join(" ", parts)),
                IsSelected = seed.Selected,
                IsArchived = seed.Archived,
                LegacyKey = seed.Category + "|" + seed.Family + "|" + fullName
            };

            await store.InsertNameAsync(record);
            inserted++;
        }

        var now = DateTimeOffset.UtcNow;
        var audits = new (string Action, string EntityType, string Summary, int MinutesAgo)[]
        {
            ("import.complete", "ImportBatch", "Imported synthetic Phase 4 fixture data.", 240),
            ("category.create", "Category", "Created category 'FAM'.", 200),
            ("family.create", "Family", "Created family 'الراشد'.", 160),
            ("name.create", "Name", "Created a synthetic name record.", 120),
            ("backup.create", "Backup", "Created a verified synthetic backup.", 60)
        };

        foreach (var audit in audits)
        {
            await store.InsertAuditAsync(new AuditEntry
            {
                OccurredAt = now.AddMinutes(-audit.MinutesAgo),
                Action = audit.Action,
                EntityType = audit.EntityType,
                Summary = audit.Summary
            });
        }

        var stats = await store.GetStatisticsAsync();
        Console.WriteLine($"database      {path}");
        Console.WriteLine($"categories    {stats.Categories}");
        Console.WriteLine($"families      {stats.Families}");
        Console.WriteLine($"names         {stats.Names}");
        Console.WriteLine($"selected      {stats.SelectedNames}");
        Console.WriteLine($"audit entries {audits.Length}");
        Console.WriteLine($"inserted      {inserted} synthetic names");
        return 0;
    }

    private static Category SeedCategory(string code, string name) => new()
    {
        Code = code,
        Name = name,
        SearchKey = ArabicText.NormalizeForSearch(name + " " + code),
        IsArchived = false
    };
}
