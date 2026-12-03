using System.Globalization;
using DawatiHub.Application;
using DawatiHub.Domain;

namespace DawatiHub.Documents;

public enum ReportType
{
    MainList,
    Index,
    Labels,
    Envelope,
    MissingNumbers
}

public sealed record ReportRequest(
    ReportType Type,
    string? CategoryId = null,
    string? LabelPresetName = null,
    string? LabelDesignKey = null);

public sealed record LabelPreset(
    string Key,
    string DisplayName,
    PageSetup Page,
    double CellWidthMm,
    double CellHeightMm,
    int Columns,
    int Rows,
    double GutterXMm = 0,
    double GutterYMm = 0)
{
    public int PerPage => Columns * Rows;
}

/// <summary>
/// One recovered label content design. The stock stays a separate, printer-dependent choice;
/// these values come from the corresponding legacy DataWindow (font, size and alignment).
/// </summary>
public sealed record LabelDesign(
    string Key,
    string DisplayName,
    string LegacyObject,
    string FontFamily,
    double FontSizePt,
    string Alignment);

public static class LabelDesigns
{
    public static readonly LabelDesign Laser5267 = new(
        "laser-5267",
        "5267 6-up — Monotype Koufi 20 pt",
        "dwr_label1",
        "Monotype Koufi",
        20,
        "right");

    public static readonly LabelDesign Label1x7 = new(
        "label-1x7",
        "Label 1x7 — MCS Arafat 24 pt",
        "dwr_label1x7",
        "MCS Arafat S_U normal.",
        24,
        "right");

    public static readonly LabelDesign Label2 = new(
        "label-2",
        "Label 2 — MCS Arafat 24 pt",
        "dwr_label2",
        "MCS Arafat S_U normal.",
        24,
        "right");

    public static readonly LabelDesign Label2New = new(
        "label-2-new",
        "Label 2 new — Simplified Arabic 23 pt",
        "dwr_label2_new",
        "Simplified Arabic",
        23,
        "right");

    /// <summary>
    /// <c>dw_labelx2</c> (w_label3) is deliberately not offered yet: it contains two compute
    /// objects side by side and <c>rows_per_detail=2</c>, and the legacy stock it was printed on
    /// is not recorded in the PBL. Without an original output the two-up arrangement cannot be
    /// reconstructed without guessing. It remains an owner-evidence item.
    /// </summary>
    public static IReadOnlyList<LabelDesign> Live { get; } =
        new[] { Laser5267, Label1x7, Label2, Label2New };

    public static LabelDesign ByKey(string? key)
        => Live.FirstOrDefault(d => string.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase))
           ?? Laser5267;
}

public static class LabelPresets
{
    /// <summary>
    /// The arrangement the legacy label DataWindow actually printed: a 5.5 x 1.0 inch block,
    /// six down and one across, on the 5267 label paper type (US Letter sheet).
    /// The stock's own 4 x 20 grid is available separately as a catalogue preset.
    /// </summary>
    public static readonly LabelPreset Laser5267 = new(
        "laser-5267",
        "Laser Address 0.50 x 1.75 (5267) — legacy 6-up block",
        new PageSetup(PaperSize.LaserAddress5267, PageOrientation.Portrait, 10, 10, 10, 10),
        139.7,
        25.4,
        1,
        6);

    /// <summary>
    /// Every sheet-fed stock decoded from the legacy <c>pblab60.ini</c>. Two A4 definitions are
    /// geometrically defective in the legacy file (L7164, L7656); they stay in the catalogue as
    /// evidence but are deliberately excluded here.
    /// </summary>
    public static IReadOnlyList<LabelPreset> FromLegacyStocks { get; } = LabelStockCatalog.Valid
        .Select(stock => new LabelPreset(
            stock.Key,
            $"{stock.Name} ({stock.Columns}x{stock.Rows}, {stock.WidthMm:0.##}x{stock.HeightMm:0.##} mm)",
            new PageSetup(
                stock.SheetPaper!,
                PageOrientation.Portrait,
                stock.MarginTop,
                stock.MarginRight,
                stock.MarginBottom,
                stock.MarginLeft),
            stock.WidthMm,
            stock.HeightMm,
            stock.Columns,
            stock.Rows,
            stock.GutterXMm,
            stock.GutterYMm))
        .ToArray();

    public static IReadOnlyList<LabelPreset> All { get; } =
        new[] { Laser5267 }.Concat(FromLegacyStocks).ToArray();

    public static LabelPreset ByKey(string? key)
        => All.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)) ?? Laser5267;
}

/// <summary>
/// Print content is deliberately independent of the UI language: switching the
/// application language must never change what is printed. Legacy Arabic headings
/// are kept because the business prints Arabic documents.
/// </summary>
internal static class ReportText
{
    public const string MainListTitle = "كشف الأسماء";
    public const string IndexTitle = "الفهرس";
    public const string LabelsTitle = "الملصقات";
    public const string EnvelopeTitle = "الظرف";
    public const string MissingTitle = "تقرير الأرقام الناقصة";

    public const string Category = "الفئة";
    public const string Family = "العائلة";
    public const string Serial = "تسلسل";
    public const string IntroducedBy = "ادخلت بواسطة";
    public const string RecommendedBy = "بمعرفة";
    public const string IntroducedOn = "تاريخ الإدخال";
    public const string Name = "الاسم";
    public const string Number = "ت";
    public const string Count = "عدد الأسماء";
    public const string Selected = "المختار";
    public const string NoSelection = "لا توجد أسماء مختارة.";
    public const string MaxSerial = "أعلى تسلسل";
    public const string MissingNumbers = "الأرقام الناقصة";
    public const string Duplicates = "تسلسل مكرر";
    public const string Trailing = "نقص في النهاية";
    public const string None = "لا يوجد";
}

public sealed class ReportService(IDataStore store)
{
    public async Task<DocumentModel> BuildAsync(ReportRequest request, CancellationToken cancellationToken = default)
    {
        return request.Type switch
        {
            ReportType.MainList => await BuildMainListAsync(request.CategoryId, cancellationToken),
            ReportType.Index => await BuildIndexAsync(request.CategoryId, cancellationToken),
            ReportType.Labels => await BuildLabelsAsync(request.CategoryId, request.LabelPresetName, request.LabelDesignKey, cancellationToken),
            ReportType.Envelope => await BuildEnvelopeAsync(request.CategoryId, cancellationToken),
            ReportType.MissingNumbers => await BuildMissingNumbersAsync(cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(request))
        };
    }

    private async Task<DocumentModel> BuildMainListAsync(string? categoryId, CancellationToken ct)
    {
        var selected = await store.GetSelectedAsync(5000, ct);
        var filtered = selected
            .Where(s => categoryId is null || s.Category.Id == categoryId)
            .GroupBy(s => s.Family.Id)
            .Select(g => new
            {
                Category = g.First().Category,
                Family = g.First().Family,
                Names = g.Select(x => x.Name).OrderBy(n => n.FullName, StringComparer.Ordinal).ToList()
            })
            .OrderBy(x => x.Category.Code, StringComparer.Ordinal)
            .ThenBy(x => x.Family.Serial)
            .ThenBy(x => x.Family.Code, StringComparer.Ordinal)
            .ToList();

        var sections = new List<DocumentSection>();

        if (filtered.Count == 0)
        {
            sections.Add(new DocumentSection(new DocumentBlock[]
            {
                new HeadingBlock(ReportText.MainListTitle),
                new ParagraphBlock(ReportText.NoSelection)
            }));
        }
        else
        {
            foreach (var group in filtered)
            {
                var rows = group.Names
                    .Select((name, index) => (IReadOnlyList<string>)new[]
                    {
                        (index + 1).ToString(CultureInfo.InvariantCulture),
                        NameFormatting.ComposePrintLine(name)
                    })
                    .ToList();

                var blocks = new List<DocumentBlock>
                {
                    new HeadingBlock($"{ReportText.MainListTitle} — {group.Family.Code}"),
                    new ParagraphBlock(
                        $"{ReportText.Category}: {group.Category.Code}    " +
                        $"{ReportText.Serial}: {ArabicText.FormatSerial(group.Family.Serial)}    " +
                        $"{ReportText.IntroducedOn}: {FormatDate(group.Family.IntroducedOn)}"),
                    new ParagraphBlock(
                        $"{ReportText.IntroducedBy}: {group.Family.IntroducedBy ?? "-"}    " +
                        $"{ReportText.RecommendedBy}: {group.Family.RecommendedBy ?? "-"}",
                        Secondary: true),
                    new TableBlock(
                        new[] { ReportText.Number, ReportText.Name },
                        rows,
                        new[] { 12d, 240d })
                };

                sections.Add(new DocumentSection(blocks));
            }
        }

        return new DocumentModel(ReportText.MainListTitle, PageSetup.LegacyMainList, sections);
    }

    private async Task<DocumentModel> BuildIndexAsync(string? categoryId, CancellationToken ct)
    {
        var families = await store.GetFamiliesAsync(categoryId, includeArchived: false, cancellationToken: ct);
        var rows = families
            .OrderBy(f => f.Category.Code, StringComparer.Ordinal)
            .ThenBy(f => f.Family.Serial)
            .Select(f => (IReadOnlyList<string>)new[]
            {
                ArabicText.FormatSerial(f.Family.Serial),
                f.Category.Code,
                f.Family.Code,
                f.NameCount.ToString(CultureInfo.InvariantCulture),
                f.SelectedCount.ToString(CultureInfo.InvariantCulture)
            })
            .ToList();

        var section = new DocumentSection(new DocumentBlock[]
        {
            new HeadingBlock(ReportText.IndexTitle),
            new TableBlock(
                new[]
                {
                    ReportText.Serial,
                    ReportText.Category,
                    ReportText.Family,
                    ReportText.Count,
                    ReportText.Selected
                },
                rows,
                new[] { 22d, 50d, 90d, 30d, 30d })
        });

        return new DocumentModel(ReportText.IndexTitle, PageSetup.LegacyIndex, new[] { section });
    }

    private async Task<DocumentModel> BuildLabelsAsync(
        string? categoryId,
        string? presetKey,
        string? designKey,
        CancellationToken ct)
    {
        var preset = LabelPresets.ByKey(presetKey);
        var design = LabelDesigns.ByKey(designKey);
        var selected = (await store.GetSelectedAsync(5000, ct))
            .Where(s => categoryId is null || s.Category.Id == categoryId)
            .OrderBy(s => s.Category.Code, StringComparer.Ordinal)
            .ThenBy(s => s.Family.Serial)
            .ThenBy(s => s.Name.FullName, StringComparer.Ordinal)
            .ToList();

        var cells = selected
            .Select(s => new LabelCell(NameFormatting.ComposePrintLine(s.Name)))
            .ToList();

        var sections = new List<DocumentSection>();
        for (var start = 0; start < Math.Max(cells.Count, 1); start += preset.PerPage)
        {
            var pageCells = cells.Skip(start).Take(preset.PerPage).ToList();
            sections.Add(new DocumentSection(new DocumentBlock[]
            {
                new LabelGridBlock(
                    pageCells,
                    preset.Columns,
                    preset.Rows,
                    preset.CellWidthMm,
                    preset.CellHeightMm,
                    preset.GutterXMm,
                    preset.GutterYMm,
                    design.FontFamily,
                    design.FontSizePt,
                    design.Alignment)
            }));
        }

        return new DocumentModel(ReportText.LabelsTitle, preset.Page, sections);
    }

    private async Task<DocumentModel> BuildEnvelopeAsync(string? categoryId, CancellationToken ct)
    {
        var selected = (await store.GetSelectedAsync(5000, ct))
            .Where(s => categoryId is null || s.Category.Id == categoryId)
            .OrderBy(s => s.Category.Code, StringComparer.Ordinal)
            .ThenBy(s => s.Family.Serial)
            .ThenBy(s => s.Name.FullName, StringComparer.Ordinal)
            .ToList();

        var sections = new List<DocumentSection>();
        if (selected.Count == 0)
        {
            sections.Add(new DocumentSection(new DocumentBlock[]
            {
                new HeadingBlock(ReportText.EnvelopeTitle),
                new ParagraphBlock(ReportText.NoSelection)
            }));
        }
        else
        {
            foreach (var item in selected)
            {
                sections.Add(new DocumentSection(new DocumentBlock[]
                {
                    new SpacerBlock(40),
                    // The legacy envelope prints the same single line as the label DataWindow:
                    // trim(mr) + ' ' + trim(full_name) + '     ' + trim(last_word).
                    new ParagraphBlock(NameFormatting.ComposePrintLine(item.Name))
                }));
            }
        }

        return new DocumentModel(ReportText.EnvelopeTitle, PageSetup.C5, sections);
    }

    private async Task<DocumentModel> BuildMissingNumbersAsync(CancellationToken ct)
    {
        var categories = await store.GetCategoriesAsync(includeArchived: false, cancellationToken: ct);
        var rows = new List<IReadOnlyList<string>>();
        var summary = new List<string>();

        foreach (var category in categories)
        {
            var families = await store.GetFamiliesAsync(category.Id, includeArchived: false, cancellationToken: ct);
            var diagnostics = NumberingDiagnosticsAnalyzer.Analyze(category.Id, families.Select(f => f.Family));

            rows.Add(new[]
            {
                category.Code,
                diagnostics.FamilyCount.ToString(CultureInfo.InvariantCulture),
                ArabicText.FormatSerial(diagnostics.MaxSerial),
                diagnostics.MissingNumbers.Count == 0 ? ReportText.None : FormatRanges(diagnostics.MissingNumbers),
                diagnostics.DuplicateSerials.Count == 0 ? ReportText.None : FormatRanges(diagnostics.DuplicateSerials),
                diagnostics.TrailingGapCount == 0 ? ReportText.None : diagnostics.TrailingGapCount.ToString(CultureInfo.InvariantCulture)
            });

            summary.Add($"{category.Code}: {diagnostics.TotalMissing}");
        }

        var blocks = new List<DocumentBlock>
        {
            new HeadingBlock(ReportText.MissingTitle),
            new ParagraphBlock(string.Join("    ", summary), Secondary: true),
            new TableBlock(
                new[]
                {
                    ReportText.Category,
                    ReportText.Count,
                    ReportText.MaxSerial,
                    ReportText.MissingNumbers,
                    ReportText.Duplicates,
                    ReportText.Trailing
                },
                rows,
                new[] { 45d, 25d, 25d, 95d, 40d, 30d })
        };

        var page = PageSetup.LegacyMissingNumbers;
        return new DocumentModel(ReportText.MissingTitle, page, new[] { new DocumentSection(blocks) });
    }

    private static string FormatDate(DateOnly? date)
        => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-";

    /// <summary>Compacts a list of numbers into ranges, e.g. 3-5, 8, 12.</summary>
    public static string FormatRanges(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return string.Empty;
        }

        var ordered = values.Select(v => (int)Math.Round(v)).Distinct().OrderBy(v => v).ToList();
        var parts = new List<string>();
        var start = ordered[0];
        var previous = ordered[0];

        for (var i = 1; i <= ordered.Count; i++)
        {
            var current = i < ordered.Count ? ordered[i] : int.MinValue;
            if (i < ordered.Count && current == previous + 1)
            {
                previous = current;
                continue;
            }

            parts.Add(start == previous
                ? start.ToString(CultureInfo.InvariantCulture)
                : $"{start}-{previous}");
            start = current;
            previous = current;
        }

        return string.Join(", ", parts);
    }
}

public sealed class DocumentExportService(
    HtmlDocumentRenderer htmlRenderer,
    DocxDocumentRenderer docxRenderer,
    IPdfExporter pdfExporter)
{
    public string RenderHtml(DocumentModel model) => htmlRenderer.Render(model);

    public async Task<string> ExportPdfAsync(DocumentModel model, string outputPath, CancellationToken ct = default)
        => await pdfExporter.ExportAsync(htmlRenderer.Render(model), outputPath, ct);

    public string ExportDocx(DocumentModel model, string outputPath)
    {
        docxRenderer.Render(model, outputPath);
        return Path.GetFullPath(outputPath);
    }
}
