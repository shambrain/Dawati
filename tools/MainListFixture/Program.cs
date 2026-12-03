using DawatiHub.Domain;
using DawatiHub.Infrastructure;

namespace DawatiHub.MainListFixture;

/// <summary>
/// Builds a disposable SQLite database with synthetic families that exercise the recovered
/// main-list page: a 3-name family, a 9-name family that exactly fills the first page, a
/// 10-name family that continues onto a second page, a 30-name family that spans three pages,
/// and a 2-name family. Every row is invented; no legacy record is used.
///
/// Usage: MainListFixture &lt;database-path&gt; [--force]
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("usage: MainListFixture <database-path> [--force]");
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

        var category = new Category
        {
            Code = "FAM",
            Name = "عائلة تجريبية",
            SearchKey = ArabicText.NormalizeForSearch("عائلة تجريبية")
        };
        await store.InsertCategoryAsync(category);

        var families = new (string Code, double Serial, int Count, string IntroducedBy, string RecommendedBy, DateOnly Date)[]
        {
            ("صغيرة", 1, 3, "مصدر تجريبي", "معرّف تجريبي", new DateOnly(2025, 2, 14)),
            ("تصل-للحد", 2, 9, "مصدر تجريبي", "معرّف تجريبي", new DateOnly(2025, 3, 2)),
            ("كبيرة", 3, 30, "مصدر تجريبي", "معرّف تجريبي", new DateOnly(2025, 3, 18)),
            ("متوسطة", 4, 10, "مصدر تجريبي", "معرّف تجريبي", new DateOnly(2025, 4, 9)),
            ("أخرى", 5, 2, "مصدر تجريبي", "معرّف تجريبي", new DateOnly(2025, 5, 1))
        };

        foreach (var seed in families)
        {
            var family = new Family
            {
                CategoryId = category.Id,
                Code = seed.Code,
                SearchKey = ArabicText.NormalizeForSearch(seed.Code),
                Serial = seed.Serial,
                IntroducedBy = seed.IntroducedBy,
                RecommendedBy = seed.RecommendedBy,
                IntroducedOn = seed.Date
            };
            await store.InsertFamilyAsync(family);

            for (var i = 1; i <= seed.Count; i++)
            {
                var english = seed.Serial == 3 && i % 5 == 0;
                var fullName = english
                    ? $"Synthetic Person {i:D2}"
                    : $"اسم تجريبي {seed.Serial}-{i:D2}";
                var name = new NameRecord
                {
                    FamilyId = family.Id,
                    FullName = fullName,
                    Part1 = fullName,
                    HonorificPrefix = english ? "Mr. " : "السيد/ ",
                    HonorificSuffix = english ? "Jr." : "المحترم",
                    SearchKey = ArabicText.NormalizeForSearch(fullName)
                };
                await store.InsertNameAsync(name);
            }

            await store.SetSelectionForFamilyAsync(family.Id, true);
        }

        var stats = await store.GetStatisticsAsync();
        Console.WriteLine("MAIN-LIST FIXTURE");
        Console.WriteLine($"  database    {path}");
        Console.WriteLine($"  categories  {stats.Categories}");
        Console.WriteLine($"  families    {stats.Families}");
        Console.WriteLine($"  names       {stats.Names}");
        Console.WriteLine($"  selected    {stats.SelectedNames}");
        Console.WriteLine($"  pages       first=3, 9-name=1, 10-name=2, 30-name=3, 2-name=1 (each family starts a page)");
        return stats.SelectedNames == 54 ? 0 : 4;
    }
}
