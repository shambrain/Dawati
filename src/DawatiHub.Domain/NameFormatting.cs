namespace DawatiHub.Domain;

/// <summary>
/// Recovered legacy name rules (see docs/intake/WORKFLOW-MAP.md §5).
/// </summary>
public static class NameFormatting
{
    public const string DefaultHonorificPrefix = "السيد/ ";
    public const string DefaultHonorificSuffix = "المحترم";

    /// <summary>
    /// Rebuilds the stored full name exactly the way the legacy window did:
    /// every one of the five parts is trimmed and joined with a single space,
    /// and the result is <b>not</b> trimmed again.
    /// </summary>
    public static string ComposeFullName(string? part1, string? part2, string? part3, string? part4, string? part5)
    {
        var parts = new[] { part1, part2, part3, part4, part5 };
        return string.Join(" ", parts.Select(p => (p ?? string.Empty).Trim()));
    }

    /// <summary>
    /// The legacy print line: <c>trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word)</c>.
    /// The five literal spaces are preserved deliberately.
    /// </summary>
    public static string ComposePrintLine(string honorificPrefix, string fullName, string honorificSuffix)
        => $"{honorificPrefix.Trim()} {fullName.Trim()}     {honorificSuffix.Trim()}";

    public static string ComposePrintLine(NameRecord name)
        => ComposePrintLine(name.HonorificPrefix, name.FullName, name.HonorificSuffix);
}

public sealed record FullNameComparison(string Stored, string Composed)
{
    public bool Differs => !string.Equals(Stored, Composed, StringComparison.Ordinal);
}

public static class NameRules
{
    /// <summary>Compares the stored full name with the recomputed value without changing either.</summary>
    public static FullNameComparison CompareFullName(NameRecord name)
        => new(
            name.FullName,
            NameFormatting.ComposeFullName(name.Part1, name.Part2, name.Part3, name.Part4, name.Part5));
}
