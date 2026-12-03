using DawatiHub.Domain;

namespace DawatiHub.Application;

public sealed class SearchService(IDataStore store)
{
    public Task<IReadOnlyList<NameSearchResult>> SearchNamesAsync(string query, int limit = 200, CancellationToken ct = default)
        => store.SearchNamesAsync(ArabicText.NormalizeForSearch(query), limit, ct);

    public Task<IReadOnlyList<FamilyWithCounts>> SearchFamiliesAsync(string? categoryId, string query, CancellationToken ct = default)
        => store.GetFamiliesAsync(categoryId, includeArchived: false, search: ArabicText.NormalizeForSearch(query), cancellationToken: ct);
}
