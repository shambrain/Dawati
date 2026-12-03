using DawatiHub.Application;
using DawatiHub.Domain;
using DawatiHub.Infrastructure;

namespace DawatiHub.Tests;

public sealed class FixedClock : IClock
{
    public FixedClock(DateTimeOffset now) => UtcNow = now;

    public DateTimeOffset UtcNow { get; }
    public DateOnly Today => DateOnly.FromDateTime(UtcNow.LocalDateTime);
}

/// <summary>
/// An isolated SQLite database in a unique temporary folder. Every test gets its own
/// file; no fixture contains real legacy records.
/// </summary>
public sealed class TestStore : IAsyncDisposable
{
    private TestStore(string folder, SqliteDataStore store, FixedClock clock)
    {
        Folder = folder;
        Store = store;
        Clock = clock;
        Categories = new CategoryService(store, clock);
        Families = new FamilyService(store, clock);
        Names = new NameService(store, clock);
        Selection = new SelectionService(store, clock);
        Serials = new SerialService(store, clock);
        Search = new SearchService(store);
    }

    public string Folder { get; }
    public SqliteDataStore Store { get; }
    public FixedClock Clock { get; }
    public CategoryService Categories { get; }
    public FamilyService Families { get; }
    public NameService Names { get; }
    public SelectionService Selection { get; }
    public SerialService Serials { get; }
    public SearchService Search { get; }

    public string DatabasePath => Store.DatabasePath;

    public static async Task<TestStore> CreateAsync()
    {
        var folder = Path.Combine(Path.GetTempPath(), "dawati-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero));
        var store = new SqliteDataStore(Path.Combine(folder, "dawati.db"));
        await store.InitializeAsync();
        return new TestStore(folder, store, clock);
    }

    public async Task<Category> CreateCategoryAsync(string code = "أ", string name = "الفئة الأولى")
    {
        var result = await Categories.CreateAsync(code, name);
        Assert.True(result.Success, string.Join(",", result.Errors.Select(e => e.Code)));
        return (await Store.FindCategoryByCodeAsync(code))!;
    }

    public async Task<Family> CreateFamilyAsync(string categoryId, string code, double serial)
    {
        var result = await Families.CreateAsync(categoryId, code, serial, "مصدر", "معرف", new DateOnly(2024, 1, 2));
        Assert.True(result.Success, string.Join(",", result.Errors.Select(e => e.Code)));
        return (await Store.FindFamilyByCodeAsync(categoryId, code))!;
    }

    public async Task<NameRecord> CreateNameAsync(string familyId, string fullName, params string[] parts)
    {
        var name = new NameRecord
        {
            FamilyId = familyId,
            FullName = fullName,
            Part1 = parts.Length > 0 ? parts[0] : fullName,
            Part2 = parts.Length > 1 ? parts[1] : null,
            Part3 = parts.Length > 2 ? parts[2] : null,
            Part4 = parts.Length > 3 ? parts[3] : null,
            Part5 = parts.Length > 4 ? parts[4] : null,
            HonorificPrefix = "السيد/ ",
            HonorificSuffix = "المحترم"
        };

        var result = await Names.CreateAsync(name);
        Assert.True(result.Success, string.Join(",", result.Errors.Select(e => e.Code)));
        return (await Store.GetNamesAsync(familyId, includeArchived: true, limit: 1000))
            .Single(n => n.FullName == fullName);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await Task.Yield();
            Directory.Delete(Folder, recursive: true);
        }
        catch
        {
            // Temporary test folders are disposable; a locked file must not fail a test.
        }
    }
}
