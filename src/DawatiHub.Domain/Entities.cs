namespace DawatiHub.Domain;

/// <summary>
/// A top-level grouping. Legacy name: <c>catg</c> (ظپط¦ط©).
/// </summary>
public sealed class Category
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string SearchKey { get; set; } = string.Empty;
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// The operational unit of the legacy application. Legacy name: <c>subcatg</c> (ط§ظ„ط¹ط§ط¦ظ„ط©).
/// The serial number, introduced-by, recommended-by and introduction date belong here.
/// </summary>
public sealed class Family
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string CategoryId { get; init; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string SearchKey { get; set; } = string.Empty;
    public double Serial { get; set; }
    public string? IntroducedBy { get; set; }
    public string? RecommendedBy { get; set; }
    public DateOnly? IntroducedOn { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Original legacy identity (<c>ctg|s_ctg</c>) when imported, otherwise null.</summary>
    public string? LegacyKey { get; set; }
}

/// <summary>
/// A single invitee. Legacy name: <c>name</c> (ط§ط³ظ…).
/// The five parts, both honorifics and the stored full name are independent preserved values.
/// </summary>
public sealed class NameRecord
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string FamilyId { get; init; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Part1 { get; set; }
    public string? Part2 { get; set; }
    public string? Part3 { get; set; }
    public string? Part4 { get; set; }
    public string? Part5 { get; set; }
    public string HonorificPrefix { get; set; } = NameFormatting.DefaultHonorificPrefix;
    public string HonorificSuffix { get; set; } = NameFormatting.DefaultHonorificSuffix;
    public string SearchKey { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Original legacy identity (<c>ctg|s_ctg|full_name</c>) when imported, otherwise null.</summary>
    public string? LegacyKey { get; set; }
}

public sealed class AuditEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public string Action { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public string? EntityId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? DetailJson { get; set; }
}

public sealed record NameSearchResult(NameRecord Name, Family Family, Category Category);

public sealed record FamilyWithCounts(Family Family, Category Category, int NameCount, int SelectedCount);

