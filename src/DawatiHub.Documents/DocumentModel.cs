namespace DawatiHub.Documents;

/// <summary>Physical paper size in millimetres. Never a pixel approximation.</summary>
public sealed record PaperSize(string Name, double WidthMm, double HeightMm)
{
    public static readonly PaperSize A4 = new("A4", 210, 297);
    public static readonly PaperSize A5 = new("A5", 148, 210);
    public static readonly PaperSize C5Envelope = new("C5", 162, 229);
    public static readonly PaperSize Letter = new("Letter", 215.9, 279.4);

    /// <summary>The one label stock with an absolute definition in the legacy object.</summary>
    public static readonly PaperSize LaserAddress5267 = new("Laser Address 0.50 x 1.75 5267", 215.9, 279.4);

    public override string ToString() => $"{Name} ({WidthMm:0.##}x{HeightMm:0.##} mm)";
}

public enum PageOrientation
{
    Portrait,
    Landscape
}

public sealed record PageSetup(
    PaperSize Paper,
    PageOrientation Orientation,
    double MarginTopMm,
    double MarginRightMm,
    double MarginBottomMm,
    double MarginLeftMm)
{
    public double WidthMm => Orientation == PageOrientation.Portrait ? Paper.WidthMm : Paper.HeightMm;
    public double HeightMm => Orientation == PageOrientation.Portrait ? Paper.HeightMm : Paper.WidthMm;
    public double ContentWidthMm => WidthMm - MarginLeftMm - MarginRightMm;
    public double ContentHeightMm => HeightMm - MarginTopMm - MarginBottomMm;

    public static PageSetup A4Portrait => new(PaperSize.A4, PageOrientation.Portrait, 12, 12, 12, 12);
    public static PageSetup A4Landscape => new(PaperSize.A4, PageOrientation.Landscape, 10, 10, 10, 10);

    /// <summary>
    /// Legacy main list: A4 landscape with the recovered 200/110/96/96 geometry, in the legacy
    /// order <b>L / R / T / B</b> (1/1000 in). The constructor order is
    /// top, right, bottom, left, so the values are re-ordered here deliberately.
    /// </summary>
    public static PageSetup LegacyMainList => new(PaperSize.A4, PageOrientation.Landscape, 2.44, 2.79, 2.44, 5.08);

    /// <summary>Legacy index: A4 landscape with the recovered 400/110/96/96 geometry (L / R / T / B).</summary>
    public static PageSetup LegacyIndex => new(PaperSize.A4, PageOrientation.Landscape, 2.44, 2.79, 2.44, 10.16);

    /// <summary>Legacy missing-serial report: A4 landscape with 110/110/96/96 geometry (L / R / T / B).</summary>
    public static PageSetup LegacyMissingNumbers => new(PaperSize.A4, PageOrientation.Landscape, 2.44, 2.79, 2.44, 2.79);

    /// <summary>Legacy envelope default: C5 (the menu's 23x16), landscape.</summary>
    public static PageSetup C5 => new(PaperSize.C5Envelope, PageOrientation.Landscape, 10, 10, 10, 10);
}

public abstract record DocumentBlock;

public sealed record HeadingBlock(string Text, int Level = 1) : DocumentBlock;

public sealed record ParagraphBlock(string Text, bool Secondary = false) : DocumentBlock;

public sealed record TableBlock(
    IReadOnlyList<string> Headers,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    IReadOnlyList<double>? ColumnWidthsMm = null) : DocumentBlock;

public sealed record LabelCell(string Primary, string? Secondary = null);

public enum FixedTextAlign
{
    Left,
    Right,
    Center
}

/// <summary>
/// Presentation direction for a fixed text box. <see cref="Auto"/> delegates to the Unicode
/// Bidirectional Algorithm's first-strong-character rule, which is what a mixed Arabic/English
/// name needs; the stored string is never reordered.
/// </summary>
public enum FixedTextDirection
{
    Auto,
    LeftToRight,
    RightToLeft
}

/// <summary>Why a fixed text box exists. Tests use this to reconcile records, not text contents.</summary>
public enum FixedTextRole
{
    PageHeader,
    GroupHeader,
    DetailName,
    DetailNumber,
    PageFooter,
    Annotation
}

/// <summary>
/// One absolutely positioned text object on a fixed page. Coordinates are physical millimetres
/// from the top-left of the paper, not from the content area, so a recovered DataWindow band can
/// be placed without re-deriving it from headings, paragraphs or a table.
/// </summary>
public sealed record FixedText(
    string Text,
    double LeftMm,
    double TopMm,
    double WidthMm,
    double HeightMm,
    string FontFamily,
    double FontSizePt,
    bool Bold,
    FixedTextAlign Align,
    FixedTextDirection Direction,
    FixedTextRole Role,
    string? LegacyObject = null,
    bool Boxed = false);

/// <summary>A rule recovered from a DataWindow <c>line</c> object, in physical millimetres.</summary>
public sealed record FixedRule(
    double LeftMm,
    double TopMm,
    double WidthMm,
    double ThicknessMm,
    string Color = "#000000");

public sealed record FixedPage(
    IReadOnlyList<FixedText> Items,
    IReadOnlyList<FixedRule>? Rules = null)
{
    public IReadOnlyList<FixedRule> RuleList => Rules ?? Array.Empty<FixedRule>();
}

/// <summary>
/// A fixed, pre-paginated report. Each page is rendered at the physical paper size; no browser
/// or Word flow decides where a band or row lands.
/// </summary>
public sealed record FixedPagesBlock(
    IReadOnlyList<FixedPage> Pages,
    int RecordCount,
    IReadOnlyList<string>? Warnings = null) : DocumentBlock
{
    public IReadOnlyList<string> WarningList => Warnings ?? Array.Empty<string>();
}

public sealed record LabelGridBlock(
    IReadOnlyList<LabelCell> Cells,
    int Columns,
    int Rows,
    double CellWidthMm,
    double CellHeightMm,
    double GutterXMm = 0,
    double GutterYMm = 0,
    string? FontFamily = null,
    double? FontSizePt = null,
    string? Alignment = null) : DocumentBlock;

public sealed record SpacerBlock(double HeightMm) : DocumentBlock;

public sealed record DocumentSection(IReadOnlyList<DocumentBlock> Blocks);

public sealed record DocumentModel(
    string Title,
    PageSetup Page,
    IReadOnlyList<DocumentSection> Sections)
{
    public bool IsEmpty => Sections.Count == 0;
}
