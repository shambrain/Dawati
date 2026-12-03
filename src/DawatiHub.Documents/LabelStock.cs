using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DawatiHub.Documents;

/// <summary>
/// One label stock exactly as PowerBuilder 6 recorded it in <c>pblab60.ini</c>.
/// The file is the legacy printer-setup source: 97 stocks, two unit systems
/// (<c>units=2</c> = 0.001 inch, <c>units=3</c> = 0.01 mm) and margins/gutters per stock.
/// All values below are millimetres converted once, at load time, from those integers.
/// </summary>
public sealed record LabelStock
{
    public required string Name { get; init; }
    public required int Units { get; init; }
    public required int Columns { get; init; }
    public required int Rows { get; init; }
    public required double WidthMm { get; init; }
    public required double HeightMm { get; init; }
    public required double GutterXMm { get; init; }
    public required double GutterYMm { get; init; }
    public required double MarginLeft { get; init; }
    public required double MarginRight { get; init; }
    public required double MarginTop { get; init; }
    public required double MarginBottom { get; init; }

    /// <summary>Total width the stock geometry needs, margins included.</summary>
    public required double SheetWMm { get; init; }

    /// <summary>Total height the stock geometry needs, margins included.</summary>
    public required double SheetHMm { get; init; }

    /// <summary>"A4", "Letter", "Other" or "Oversize" as classified at decode time.</summary>
    public required string Paper { get; init; }

    public bool IsA4 => Math.Abs(SheetWMm - 210) <= 0.5 && Math.Abs(SheetHMm - 297) <= 0.5;
    public bool IsLetter => Math.Abs(SheetWMm - 215.9) <= 0.5 && Math.Abs(SheetHMm - 279.4) <= 0.5;

    /// <summary>
    /// A stock whose name promises an A4 sheet but whose geometry does not fit A4.
    /// The legacy evidence contains exactly two of these (L7164 and L7656); they are kept
    /// visible as evidence but must never be offered as a working preset.
    /// </summary>
    public bool IsDefectiveA4 =>
        Name.StartsWith("Laser-A4", StringComparison.OrdinalIgnoreCase) && !IsA4;

    /// <summary>Sheet paper for sheet-fed stocks; null for continuous (pin-fed) stock.</summary>
    public PaperSize? SheetPaper =>
        IsA4 ? PaperSize.A4
        : IsLetter ? PaperSize.Letter
        : Name.StartsWith("Pin Fed", StringComparison.OrdinalIgnoreCase) ? null
        : null;

    public string Key => "stock-" + Slug(Name);

    private static string Slug(string value)
    {
        var chars = value.ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-')
            .ToArray();
        var slug = new string(chars);
        while (slug.Contains("--", StringComparison.Ordinal))
        {
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        }

        return slug.Trim('-');
    }
}

/// <summary>
/// The complete legacy label-stock catalogue, decoded from <c>pblab60.ini</c>.
/// Loading is read-only and deterministic; the embedded JSON is a byte-for-byte
/// conversion of the INI geometry, not a hand-written approximation.
/// </summary>
public static class LabelStockCatalog
{
    private const string ResourceName = "DawatiHub.Documents.LabelStocks.pblab60-stocks.json";

    private static readonly Lazy<IReadOnlyList<LabelStock>> Loaded = new(Load, isThreadSafe: true);

    public static IReadOnlyList<LabelStock> All => Loaded.Value;

    /// <summary>Stocks that can be printed as a page: sheet-fed and geometrically valid.</summary>
    public static IReadOnlyList<LabelStock> Valid { get; } = Loaded.Value
        .Where(s => !s.IsDefectiveA4 && (s.IsA4 || s.IsLetter))
        .ToArray();

    public static IReadOnlyList<LabelStock> DefectiveA4 { get; } = Loaded.Value
        .Where(s => s.IsDefectiveA4)
        .ToArray();

    /// <summary>Continuous tractor-feed stock, preserved but not printable as a page here.</summary>
    public static IReadOnlyList<LabelStock> Continuous { get; } = Loaded.Value
        .Where(s => s.Name.StartsWith("Pin Fed", StringComparison.OrdinalIgnoreCase))
        .ToArray();

    public static LabelStock? Find(string name) =>
        All.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.Ordinal));

    private static IReadOnlyList<LabelStock> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded label stock resource '{ResourceName}' is missing.");

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        return JsonSerializer.Deserialize<List<LabelStock>>(stream, options)
            ?? throw new InvalidOperationException("The label stock catalogue is empty.");
    }
}
