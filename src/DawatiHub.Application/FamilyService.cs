using DawatiHub.Domain;

namespace DawatiHub.Application;

public sealed class FamilyService(IDataStore store, IClock clock)
{
    public Task<IReadOnlyList<FamilyWithCounts>> ListAsync(string? categoryId = null, bool includeArchived = false, string? search = null, CancellationToken ct = default)
        => store.GetFamiliesAsync(categoryId, includeArchived, search, ct);

    public async Task<OperationResult> CreateAsync(
        string categoryId,
        string code,
        double serial,
        string? introducedBy,
        string? recommendedBy,
        DateOnly? introducedOn,
        CancellationToken ct = default)
    {
        code = code.Trim();
        var errors = Validation.Family(code, serial).ToList();

        if (string.IsNullOrWhiteSpace(categoryId))
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(categoryId)));
        }
        else if (await store.FindCategoryAsync(categoryId, ct) is null)
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(categoryId)));
        }

        if (errors.Count == 0 && await store.FindFamilyByCodeAsync(categoryId, code, ct) is not null)
        {
            errors.Add(new ValidationError(ValidationCodes.Duplicate, nameof(code)));
        }

        if (errors.Count > 0)
        {
            return OperationResult.Fail(errors);
        }

        var now = clock.UtcNow;
        var family = new Family
        {
            CategoryId = categoryId,
            Code = code,
            SearchKey = ArabicText.NormalizeForSearch(code),
            Serial = serial,
            IntroducedBy = Clean(introducedBy),
            RecommendedBy = Clean(recommendedBy),
            IntroducedOn = introducedOn,
            CreatedAt = now,
            UpdatedAt = now
        };

        await store.InsertFamilyAsync(family, ct);
        await AuditAsync("family.create", family.Id, $"Created family '{code}' serial {ArabicText.FormatSerial(serial)}.", ct);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(
        string id,
        string code,
        double serial,
        string? introducedBy,
        string? recommendedBy,
        DateOnly? introducedOn,
        CancellationToken ct = default)
    {
        code = code.Trim();
        var errors = Validation.Family(code, serial).ToList();

        var family = await store.FindFamilyAsync(id, ct);
        if (family is null)
        {
            return OperationResult.Fail(new ValidationError(ValidationCodes.Required, nameof(id)));
        }

        if (errors.Count == 0)
        {
            var duplicate = await store.FindFamilyByCodeAsync(family.CategoryId, code, ct);
            if (duplicate is not null && duplicate.Id != id)
            {
                errors.Add(new ValidationError(ValidationCodes.Duplicate, nameof(code)));
            }
        }

        if (errors.Count > 0)
        {
            return OperationResult.Fail(errors);
        }

        family.Code = code;
        family.SearchKey = ArabicText.NormalizeForSearch(code);
        family.Serial = serial;
        family.IntroducedBy = Clean(introducedBy);
        family.RecommendedBy = Clean(recommendedBy);
        family.IntroducedOn = introducedOn;
        family.UpdatedAt = clock.UtcNow;

        await store.UpdateFamilyAsync(family, ct);
        await AuditAsync("family.update", family.Id, $"Updated family '{code}' serial {ArabicText.FormatSerial(serial)}.", ct);
        return OperationResult.Ok();
    }

    /// <summary>
    /// The legacy window expects the database to refuse deleting a family that still has
    /// names. Dawati replaces hard deletion with archive, but keeps the same guard:
    /// archiving is reported together with the affected names and never cascades.
    /// </summary>
    public async Task<ImpactPreview> GetArchiveImpactAsync(string id, CancellationToken ct = default)
    {
        var family = await store.FindFamilyAsync(id, ct);
        if (family is null)
        {
            return new ImpactPreview(0, 0, Array.Empty<string>());
        }

        var count = await store.CountNamesAsync(id, ct);
        return new ImpactPreview(1, count, new[] { family.Code });
    }

    public async Task<OperationResult> SetArchivedAsync(string id, bool archived, CancellationToken ct = default)
    {
        var family = await store.FindFamilyAsync(id, ct);
        if (family is null)
        {
            return OperationResult.Fail(new ValidationError(ValidationCodes.Required, nameof(id)));
        }

        if (archived)
        {
            var names = await store.CountNamesAsync(id, ct);
            if (names > 0)
            {
                return OperationResult.Fail(new ValidationError(ValidationCodes.HasDependents, nameof(id)));
            }
        }

        await store.SetFamilyArchivedAsync(id, archived, ct);
        await AuditAsync(
            archived ? "family.archive" : "family.restore",
            id,
            archived ? $"Archived family '{family.Code}'." : $"Restored family '{family.Code}'.",
            ct);
        return OperationResult.Ok();
    }

    private static string? Clean(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }

    private Task AuditAsync(string action, string entityId, string summary, CancellationToken ct)
        => store.InsertAuditAsync(new AuditEntry
        {
            OccurredAt = clock.UtcNow,
            Action = action,
            EntityType = "Family",
            EntityId = entityId,
            Summary = summary
        }, ct);
}
