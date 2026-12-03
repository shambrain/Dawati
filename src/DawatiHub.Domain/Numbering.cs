namespace DawatiHub.Domain;

public sealed record SerialChange(string FamilyId, string FamilyCode, double OldSerial, double NewSerial)
{
    public bool Changed => Math.Abs(OldSerial - NewSerial) > 0.0000001;
}

public sealed record RenumberPlan(string CategoryId, IReadOnlyList<SerialChange> Changes)
{
    public int ChangedCount => Changes.Count(c => c.Changed);
    public bool IsNoOp => ChangedCount == 0;
}

/// <summary>
/// The legacy "fill missing numbers" command was in fact a full 1..N renumber, committed
/// once per category. Dawati keeps the behaviour but makes it a previewed, single
/// transaction with an undo record (docs/intake/WORKFLOW-MAP.md §7.1).
/// </summary>
public static class SerialNumbering
{
    public static RenumberPlan Plan(string categoryId, IEnumerable<Family> families)
    {
        var ordered = families
            .OrderBy(f => f.Serial)
            .ThenBy(f => f.Code, StringComparer.Ordinal)
            .ToList();

        var changes = new List<SerialChange>(ordered.Count);
        for (var index = 0; index < ordered.Count; index++)
        {
            var family = ordered[index];
            changes.Add(new SerialChange(family.Id, family.Code, family.Serial, index + 1));
        }

        return new RenumberPlan(categoryId, changes);
    }
}

public sealed record NumberingDiagnostics(
    string CategoryId,
    int FamilyCount,
    double MinSerial,
    double MaxSerial,
    IReadOnlyList<double> MissingNumbers,
    IReadOnlyList<double> DuplicateSerials,
    IReadOnlyList<double> NonIntegralSerials,
    IReadOnlyList<double> NonPositiveSerials,
    int TrailingGapCount)
{
    public bool IsClean =>
        MissingNumbers.Count == 0 &&
        DuplicateSerials.Count == 0 &&
        NonIntegralSerials.Count == 0 &&
        NonPositiveSerials.Count == 0;

    public int TotalMissing => MissingNumbers.Count;
}

/// <summary>
/// A correct replacement for the defective legacy missing-number report:
/// leading, interior <b>and trailing</b> gaps are reported, and duplicates or
/// non-positive values are surfaced as data-quality warnings instead of hanging.
/// </summary>
public static class NumberingDiagnosticsAnalyzer
{
    public static NumberingDiagnostics Analyze(string categoryId, IEnumerable<Family> families)
    {
        var list = families.ToList();
        var serials = list.Select(f => f.Serial).ToList();

        var duplicates = serials
            .GroupBy(s => s)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .OrderBy(s => s)
            .ToList();

        var nonIntegral = serials
            .Where(s => Math.Abs(s - Math.Round(s)) > 0.0000001)
            .Distinct()
            .OrderBy(s => s)
            .ToList();

        var nonPositive = serials
            .Where(s => s < 1)
            .Distinct()
            .OrderBy(s => s)
            .ToList();

        var present = serials.Where(s => s >= 1).Select(s => Math.Round(s)).ToHashSet();
        var maxSerial = serials.Count == 0 ? 0 : serials.Max();
        var upper = Math.Max(list.Count, (int)Math.Floor(maxSerial));

        var missing = new List<double>();
        for (var n = 1; n <= upper; n++)
        {
            if (!present.Contains(n))
            {
                missing.Add(n);
            }
        }

        // A trailing gap exists when the highest serial is below the family count,
        // i.e. the numbering stopped short of the number of families.
        var trailing = list.Count - (int)Math.Floor(maxSerial);
        if (trailing < 0)
        {
            trailing = 0;
        }

        return new NumberingDiagnostics(
            categoryId,
            list.Count,
            serials.Count == 0 ? 0 : serials.Min(),
            maxSerial,
            missing,
            duplicates,
            nonIntegral,
            nonPositive,
            trailing);
    }
}
