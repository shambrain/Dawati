using DawatiHub.Domain;

namespace DawatiHub.Application;

public sealed class CategoryService(IDataStore store, IClock clock)
{
    public Task<IReadOnlyList<Category>> ListAsync(bool includeArchived = false, CancellationToken ct = default)
        => store.GetCategoriesAsync(includeArchived, ct);

    public async Task<OperationResult> CreateAsync(string code, string name, CancellationToken ct = default)
    {
        code = code.Trim();
        name = name.Trim();

        var errors = Validation.Category(code, name).ToList();
        if (errors.Count == 0)
        {
            var existing = await store.FindCategoryByCodeAsync(code, ct);
            if (existing is not null)
            {
                errors.Add(new ValidationError(ValidationCodes.Duplicate, nameof(code)));
            }
        }

        if (errors.Count > 0)
        {
            return OperationResult.Fail(errors);
        }

        var now = clock.UtcNow;
        var category = new Category
        {
            Code = code,
            Name = name,
            SearchKey = ArabicText.NormalizeForSearch($"{code} {name}"),
            CreatedAt = now,
            UpdatedAt = now
        };

        await store.InsertCategoryAsync(category, ct);
        await AuditAsync("category.create", "Category", category.Id, $"Created category '{code}'.", ct);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(string id, string code, string name, CancellationToken ct = default)
    {
        code = code.Trim();
        name = name.Trim();

        var errors = Validation.Category(code, name).ToList();
        if (errors.Count == 0)
        {
            var duplicate = await store.FindCategoryByCodeAsync(code, ct);
            if (duplicate is not null && duplicate.Id != id)
            {
                errors.Add(new ValidationError(ValidationCodes.Duplicate, nameof(code)));
            }
        }

        if (errors.Count > 0)
        {
            return OperationResult.Fail(errors);
        }

        var category = await store.FindCategoryAsync(id, ct);
        if (category is null)
        {
            return OperationResult.Fail(new ValidationError(ValidationCodes.Required, nameof(id)));
        }

        category.Code = code;
        category.Name = name;
        category.SearchKey = ArabicText.NormalizeForSearch($"{code} {name}");
        category.UpdatedAt = clock.UtcNow;

        await store.UpdateCategoryAsync(category, ct);
        await AuditAsync("category.update", "Category", category.Id, $"Updated category '{code}'.", ct);
        return OperationResult.Ok();
    }

    public async Task<ImpactPreview> GetArchiveImpactAsync(string id, CancellationToken ct = default)
    {
        var families = await store.CountFamiliesAsync(id, ct);
        var names = await store.CountNamesInCategoryAsync(id, ct);
        var all = await store.GetFamiliesAsync(id, includeArchived: false, cancellationToken: ct);
        return new ImpactPreview(families, names, all.Select(f => f.Family.Code).ToList());
    }

    public async Task<OperationResult> SetArchivedAsync(string id, bool archived, CancellationToken ct = default)
    {
        var category = await store.FindCategoryAsync(id, ct);
        if (category is null)
        {
            return OperationResult.Fail(new ValidationError(ValidationCodes.Required, nameof(id)));
        }

        await store.SetCategoryArchivedAsync(id, archived, ct);
        await AuditAsync(
            archived ? "category.archive" : "category.restore",
            "Category",
            id,
            archived ? $"Archived category '{category.Code}'." : $"Restored category '{category.Code}'.",
            ct);
        return OperationResult.Ok();
    }

    private Task AuditAsync(string action, string entityType, string entityId, string summary, CancellationToken ct)
        => store.InsertAuditAsync(new AuditEntry
        {
            OccurredAt = clock.UtcNow,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Summary = summary
        }, ct);
}
