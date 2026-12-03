using DawatiHub.Domain;

namespace DawatiHub.Application;

public sealed record RenumberBatch(
    string Id,
    string CategoryId,
    DateTimeOffset CreatedAt,
    IReadOnlyList<SerialChange> Changes,
    bool IsUndone);

/// <summary>
/// Persistence boundary. Implemented by the SQLite store; kept as an interface so a
/// central service can replace the local store later without touching the UI.
/// </summary>
public interface IDataStore
{
    string DatabasePath { get; }

    Task InitializeAsync(CancellationToken cancellationToken = default);

    Task<StoreStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default);
    Task<StoreIntegrity> CheckIntegrityAsync(CancellationToken cancellationToken = default);

    // Categories
    Task<IReadOnlyList<Category>> GetCategoriesAsync(bool includeArchived = false, CancellationToken cancellationToken = default);
    Task<Category?> FindCategoryAsync(string id, CancellationToken cancellationToken = default);
    Task<Category?> FindCategoryByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task InsertCategoryAsync(Category category, CancellationToken cancellationToken = default);
    Task UpdateCategoryAsync(Category category, CancellationToken cancellationToken = default);
    Task SetCategoryArchivedAsync(string id, bool archived, CancellationToken cancellationToken = default);
    Task<int> CountFamiliesAsync(string categoryId, CancellationToken cancellationToken = default);
    Task<int> CountNamesInCategoryAsync(string categoryId, CancellationToken cancellationToken = default);

    // Families
    Task<IReadOnlyList<FamilyWithCounts>> GetFamiliesAsync(string? categoryId = null, bool includeArchived = false, string? search = null, CancellationToken cancellationToken = default);
    Task<Family?> FindFamilyAsync(string id, CancellationToken cancellationToken = default);
    Task<Family?> FindFamilyByCodeAsync(string categoryId, string code, CancellationToken cancellationToken = default);
    Task InsertFamilyAsync(Family family, CancellationToken cancellationToken = default);
    Task UpdateFamilyAsync(Family family, CancellationToken cancellationToken = default);
    Task SetFamilyArchivedAsync(string id, bool archived, CancellationToken cancellationToken = default);
    Task<int> CountNamesAsync(string familyId, CancellationToken cancellationToken = default);

    // Names
    Task<IReadOnlyList<NameRecord>> GetNamesAsync(string? familyId = null, bool includeArchived = false, bool selectedOnly = false, string? search = null, int limit = 1000, CancellationToken cancellationToken = default);
    Task<NameRecord?> FindNameAsync(string id, CancellationToken cancellationToken = default);
    Task InsertNameAsync(NameRecord name, CancellationToken cancellationToken = default);
    Task UpdateNameAsync(NameRecord name, CancellationToken cancellationToken = default);
    Task SetNameArchivedAsync(string id, bool archived, CancellationToken cancellationToken = default);
    Task SetNameSelectedAsync(string id, bool selected, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NameSearchResult>> SearchNamesAsync(string query, int limit = 200, CancellationToken cancellationToken = default);

    // Selection
    Task<int> SetSelectionForCategoryAsync(string categoryId, bool selected, CancellationToken cancellationToken = default);
    Task<int> SetSelectionForFamilyAsync(string familyId, bool selected, CancellationToken cancellationToken = default);
    Task<int> SetSelectionForRangeAsync(string categoryId, double from, double to, bool selected, CancellationToken cancellationToken = default);
    Task<int> ClearSelectionAsync(CancellationToken cancellationToken = default);
    Task<int> CountSelectedAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NameSearchResult>> GetSelectedAsync(int limit = 2000, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every selected, non-archived name in the legacy main-list order
    /// (<c>subcatg.sn, name.ctg, name.s_ctg, name.full_name</c>), read in pages so a large
    /// selection cannot be silently truncated. <paramref name="pageSize"/> is exposed for tests
    /// of the paging loop; production callers use the default.
    /// </summary>
    Task<IReadOnlyList<NameSearchResult>> GetAllSelectedAsync(int pageSize = 2000, CancellationToken cancellationToken = default);

    // Serial renumbering
    Task ApplyRenumberAsync(string categoryId, RenumberBatch batch, CancellationToken cancellationToken = default);
    Task<RenumberBatch?> GetLastRenumberBatchAsync(CancellationToken cancellationToken = default);
    Task<RenumberBatch?> GetRenumberBatchAsync(string batchId, CancellationToken cancellationToken = default);
    Task MarkRenumberBatchUndoneAsync(string batchId, CancellationToken cancellationToken = default);

    // Audit
    Task InsertAuditAsync(AuditEntry entry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditEntry>> GetAuditAsync(int limit = 100, CancellationToken cancellationToken = default);
}
