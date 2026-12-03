using DawatiHub.Domain;

namespace DawatiHub.Application;

public sealed class NameService(IDataStore store, IClock clock)
{
    public Task<IReadOnlyList<NameRecord>> ListAsync(string? familyId = null, bool includeArchived = false, bool selectedOnly = false, string? search = null, CancellationToken ct = default)
        => store.GetNamesAsync(familyId, includeArchived, selectedOnly, search, cancellationToken: ct);

    public Task<IReadOnlyList<NameSearchResult>> SearchAsync(string query, CancellationToken ct = default)
        => store.SearchNamesAsync(query, cancellationToken: ct);

    public static FullNameComparison Compare(NameRecord name) => NameRules.CompareFullName(name);

    public async Task<OperationResult> CreateAsync(NameRecord name, CancellationToken ct = default)
    {
        name.FullName = (name.FullName ?? string.Empty).Trim();
        name.Part1 = Clean(name.Part1);
        name.Part2 = Clean(name.Part2);
        name.Part3 = Clean(name.Part3);
        name.Part4 = Clean(name.Part4);
        name.Part5 = Clean(name.Part5);
        name.HonorificPrefix = (name.HonorificPrefix ?? string.Empty).Trim();
        name.HonorificSuffix = (name.HonorificSuffix ?? string.Empty).Trim();

        var errors = Validation.Name(name).ToList();
        if (errors.Count == 0 && name.FullName.Length > 130)
        {
            errors.Add(new ValidationError(ValidationCodes.Required, nameof(name.FullName)));
        }

        if (errors.Count == 0)
        {
            var siblings = await store.GetNamesAsync(name.FamilyId, includeArchived: true, cancellationToken: ct);
            if (siblings.Any(n => string.Equals(n.FullName, name.FullName, StringComparison.Ordinal)))
            {
                errors.Add(new ValidationError(ValidationCodes.Duplicate, nameof(name.FullName)));
            }
        }

        if (errors.Count > 0)
        {
            return OperationResult.Fail(errors);
        }

        var now = clock.UtcNow;
        name.CreatedAt = now;
        name.UpdatedAt = now;
        name.SearchKey = ArabicText.NormalizeForSearch(
            $"{name.FullName} {name.Part1} {name.Part2} {name.Part3} {name.Part4} {name.Part5}");

        await store.InsertNameAsync(name, ct);
        await AuditAsync("name.create", name.Id, $"Created name in family {name.FamilyId}.", ct);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(NameRecord name, CancellationToken ct = default)
    {
        name.FullName = (name.FullName ?? string.Empty).Trim();
        name.Part1 = Clean(name.Part1);
        name.Part2 = Clean(name.Part2);
        name.Part3 = Clean(name.Part3);
        name.Part4 = Clean(name.Part4);
        name.Part5 = Clean(name.Part5);
        name.HonorificPrefix = (name.HonorificPrefix ?? string.Empty).Trim();
        name.HonorificSuffix = (name.HonorificSuffix ?? string.Empty).Trim();

        var errors = Validation.Name(name).ToList();
        if (errors.Count == 0)
        {
            var siblings = await store.GetNamesAsync(name.FamilyId, includeArchived: true, cancellationToken: ct);
            if (siblings.Any(n => n.Id != name.Id && string.Equals(n.FullName, name.FullName, StringComparison.Ordinal)))
            {
                errors.Add(new ValidationError(ValidationCodes.Duplicate, nameof(name.FullName)));
            }
        }

        if (errors.Count > 0)
        {
            return OperationResult.Fail(errors);
        }

        name.UpdatedAt = clock.UtcNow;
        name.SearchKey = ArabicText.NormalizeForSearch(
            $"{name.FullName} {name.Part1} {name.Part2} {name.Part3} {name.Part4} {name.Part5}");

        await store.UpdateNameAsync(name, ct);
        await AuditAsync("name.update", name.Id, $"Updated name in family {name.FamilyId}.", ct);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> SetArchivedAsync(string id, bool archived, CancellationToken ct = default)
    {
        var name = await store.FindNameAsync(id, ct);
        if (name is null)
        {
            return OperationResult.Fail(new ValidationError(ValidationCodes.Required, nameof(id)));
        }

        await store.SetNameArchivedAsync(id, archived, ct);
        await AuditAsync(
            archived ? "name.archive" : "name.restore",
            id,
            archived ? "Archived a name." : "Restored a name.",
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
            EntityType = "Name",
            EntityId = entityId,
            Summary = summary
        }, ct);
}
