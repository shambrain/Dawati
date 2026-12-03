using DawatiHub.Domain;

namespace DawatiHub.Application;

public sealed class SelectionService(IDataStore store, IClock clock)
{
    public Task<int> CountAsync(CancellationToken ct = default) => store.CountSelectedAsync(ct);

    public Task<IReadOnlyList<NameSearchResult>> ListSelectedAsync(int limit = 2000, CancellationToken ct = default)
        => store.GetSelectedAsync(limit, ct);

    public async Task<int> SelectCategoryAsync(string categoryId, bool selected, CancellationToken ct = default)
    {
        var affected = await store.SetSelectionForCategoryAsync(categoryId, selected, ct);
        await AuditAsync(
            selected ? "selection.category.select" : "selection.category.clear",
            "Category",
            categoryId,
            selected ? $"Selected {affected} names in a category." : $"Cleared {affected} names in a category.",
            ct);
        return affected;
    }

    public async Task<int> SelectFamilyAsync(string familyId, bool selected, CancellationToken ct = default)
    {
        var affected = await store.SetSelectionForFamilyAsync(familyId, selected, ct);
        await AuditAsync(
            selected ? "selection.family.select" : "selection.family.clear",
            "Family",
            familyId,
            selected ? $"Selected {affected} names in a family." : $"Cleared {affected} names in a family.",
            ct);
        return affected;
    }

    public async Task<OperationResult<int>> SelectRangeAsync(string categoryId, double from, double to, bool selected, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(categoryId))
        {
            return OperationResult<int>.Fail(new ValidationError(ValidationCodes.Required, nameof(categoryId)));
        }

        if (from > to)
        {
            return OperationResult<int>.Fail(new ValidationError(ValidationCodes.RangeInvalid, nameof(from)));
        }

        var affected = await store.SetSelectionForRangeAsync(categoryId, from, to, selected, ct);
        await AuditAsync(
            selected ? "selection.range.select" : "selection.range.clear",
            "Category",
            categoryId,
            selected
                ? $"Selected {affected} names in serial range {ArabicText.FormatSerial(from)}-{ArabicText.FormatSerial(to)}."
                : $"Cleared {affected} names in serial range {ArabicText.FormatSerial(from)}-{ArabicText.FormatSerial(to)}.",
            ct);
        return OperationResult<int>.Ok(affected);
    }

    public async Task<int> ClearAsync(CancellationToken ct = default)
    {
        var affected = await store.ClearSelectionAsync(ct);
        await AuditAsync("selection.clear", null, null, $"Cleared {affected} selected names.", ct);
        return affected;
    }

    private Task AuditAsync(string action, string? entityType, string? entityId, string summary, CancellationToken ct)
        => store.InsertAuditAsync(new AuditEntry
        {
            OccurredAt = clock.UtcNow,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Summary = summary
        }, ct);
}
