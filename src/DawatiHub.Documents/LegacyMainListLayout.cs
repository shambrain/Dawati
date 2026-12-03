using System.Globalization;
using DawatiHub.Domain;

namespace DawatiHub.Documents;

/// <summary>
/// A family as the legacy <c>dwr_mainlist</c> retrieve returns it: family serial, category code,
/// family code, the two introduction fields and the selected names in legacy order.
/// </summary>
public sealed record LegacyMainListFamily(
    string CategoryCode,
    string FamilyCode,
    double Serial,
    string? IntroducedBy,
    string? RecommendedBy,
    DateOnly? IntroducedOn,
    IReadOnlyList<NameRecord> Names,
    string FamilyId = "");

/// <summary>
/// Fixed-coordinate reproduction of the recovered PowerBuilder <c>dwr_mainlist</c>.
///
/// Every number in this file comes from <c>docs/PB-DATAWINDOW-SPEC.json</c>, which was parsed
/// from the exported <c>dwr_mainlist.srd</c>. Nothing is re-estimated from a screenshot.
///
/// The DataWindow declares <c>units=0</c> (PowerBuilder units), not 1/1000 inch. Its design
/// width is the right-hand end of the two horizontal rules: 2679 units. On the recovered A4
/// landscape page the printable width is 297 - 5.08 - 2.79 = 289.13 mm, so the print scale is
/// 289.13 / 2679 = 0.1079253... mm per unit. That scale is applied to x, y, width and height;
/// the same scale makes the 14 pt detail text fit its 112-unit-high object and the three 14 pt
/// group-header rows fit the 380-unit band. See docs/MAIN-FAMILY-LIST-REPLICATION.md.
/// </summary>
public static class LegacyMainListLayout
{
    public const int DesignWidthUnits = 2679; // x2 of the two header.1 rules
    public const int HeaderBandUnits = 212;
    public const int GroupHeaderBandUnits = 380;
    public const int DetailBandUnits = 124;
    public const int FooterBandUnits = 88;

    public const double ContentWidthMm = 289.13; // 297 - 5.08 - 2.79
    public const double MmPerUnit = ContentWidthMm / DesignWidthUnits;

    public const string ArialArabic = "Arial (Arabic)";
    public const string SimplifiedArabic = "Simplified Arabic";
    public const string Arial = "Arial";

    public static readonly PageSetup Page = PageSetup.LegacyMainList;

    /// <summary>
    /// The only recovered face that is not an installed family name. <c>Arial (Arabic)</c> is a
    /// legacy face alias; Arial supplies the same Arabic and Latin glyphs on this platform.
    /// Simplified Arabic and Arial are used exactly as recovered.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> FontSubstitutions =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [ArialArabic] = Arial
        };

    public static string ResolveFont(string family) =>
        FontSubstitutions.TryGetValue(family, out var resolved) ? resolved : family;

    /// <summary>First page of a family holds the page header, the group header and the footer.</summary>
    public static int FirstPageCapacity => Capacity(includeGroupHeader: true);

    /// <summary>A continuation page repeats the page header and footer but not the group header.</summary>
    public static int ContinuationPageCapacity => Capacity(includeGroupHeader: false);

    public static double Mm(double powerBuilderUnits) => powerBuilderUnits * MmPerUnit;

    public static FixedPagesBlock Build(IReadOnlyList<LegacyMainListFamily> families, DateOnly printedOn)
    {
        ArgumentNullException.ThrowIfNull(families);

        var pages = new List<FixedPage>();
        var warnings = new List<string>();
        var recordCount = 0;
        var pageNumber = 0;

        foreach (var family in families)
        {
            if (family.Names.Count == 0)
            {
                continue;
            }

            var start = 0;
            var firstPage = true;
            while (start < family.Names.Count)
            {
                pageNumber++;
                var capacity = firstPage ? FirstPageCapacity : ContinuationPageCapacity;
                var take = Math.Min(capacity, family.Names.Count - start);
                var items = new List<FixedText>();
                var rules = new List<FixedRule>();

                AddPageHeader(items, printedOn);
                if (firstPage)
                {
                    AddGroupHeader(items, rules, family);
                }

                for (var row = 0; row < take; row++)
                {
                    // cumulativeSum(1 for group 1) restarts for each family, not for each page.
                    AddDetail(
                        items,
                        family,
                        family.Names[start + row],
                        pageRowIndex: row,
                        familyNumber: start + row + 1,
                        firstPage,
                        warnings);
                }

                AddFooter(items, pageNumber);
                VerifyPage(items, rules, family, pageNumber);

                pages.Add(new FixedPage(items, rules));
                recordCount += take;
                start += take;
                firstPage = false;
            }
        }

        var expected = families.Sum(f => f.Names.Count);
        if (recordCount != expected)
        {
            throw new InvalidOperationException(
                $"main-list reconciliation failed: {recordCount} printed occurrences for {expected} input records");
        }

        return new FixedPagesBlock(pages, recordCount, warnings);
    }

    private static int Capacity(bool includeGroupHeader)
    {
        var available = Page.ContentHeightMm
            - Mm(HeaderBandUnits)
            - (includeGroupHeader ? Mm(GroupHeaderBandUnits) : 0)
            - Mm(FooterBandUnits);

        return (int)Math.Floor(available / Mm(DetailBandUnits) + 1e-9);
    }

    private static void AddPageHeader(List<FixedText> items, DateOnly printedOn)
    {
        // text(band=header alignment="2" x=1079 y=104 height=96 width=1408)
        // Arial (Arabic) -16 bold. The empty st_coname object (x=1317, width=37) is skipped:
        // its text is empty in the recovered source and w_mainlist.open leaves it commented out.
        items.Add(Text(
            1079, 104, 1408, 96,
            "التقرير الرئيسي",
            ArialArabic, 16, bold: true, FixedTextAlign.Center, FixedTextDirection.RightToLeft,
            FixedTextRole.PageHeader, legacyObject: "text(header) report title"));

        // compute(band=header expression="today()" format="yyyy/mm/dd" x=9 y=112 ...)
        items.Add(Text(
            9, 112, 393, 72,
            printedOn.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture),
            ArialArabic, 10, bold: true, FixedTextAlign.Left, FixedTextDirection.LeftToRight,
            FixedTextRole.PageHeader, legacyObject: "compute(header) today()"));

        // text(band=header x=421 y=116 ...) " :تاريخ  طباعة الكشف " — two spaces after تاريخ.
        items.Add(Text(
            421, 116, 507, 64,
            " :تاريخ  طباعة الكشف ",
            ArialArabic, 10, bold: true, FixedTextAlign.Left, FixedTextDirection.RightToLeft,
            FixedTextRole.PageHeader, legacyObject: "text(header) print-date label"));
    }

    private static void AddGroupHeader(List<FixedText> items, List<FixedRule> rules, LegacyMainListFamily family)
    {
        var groupTop = Mm(HeaderBandUnits);

        // The recovered group header has two black rules from x=0 to x=2679 at y=0 and y=376,
        // pen width 5 units. They are drawn centred on the recovered coordinate.
        var ruleThickness = Mm(5);
        var ruleTop = Page.MarginTopMm + Mm(HeaderBandUnits) - ruleThickness / 2;
        rules.Add(new FixedRule(Page.MarginLeftMm, ruleTop, Mm(DesignWidthUnits), ruleThickness));
        rules.Add(new FixedRule(
            Page.MarginLeftMm,
            Page.MarginTopMm + Mm(HeaderBandUnits + 376) - ruleThickness / 2,
            Mm(DesignWidthUnits),
            ruleThickness));

        // Row 1: family value + label, category value + label, serial value + label.
        items.Add(Text(73, 12, 736, 120, family.FamilyCode, SimplifiedArabic, 14, true,
            FixedTextAlign.Center, FixedTextDirection.Auto, FixedTextRole.GroupHeader, "name_s_ctg", groupTop, boxed: true));
        items.Add(Text(823, 12, 293, 108, "العائلة", SimplifiedArabic, 14, true,
            FixedTextAlign.Center, FixedTextDirection.RightToLeft, FixedTextRole.GroupHeader, "name_s_ctg_t", groupTop, boxed: true));
        items.Add(Text(1179, 12, 649, 108, family.CategoryCode, SimplifiedArabic, 14, true,
            FixedTextAlign.Right, FixedTextDirection.Auto, FixedTextRole.GroupHeader, "name_ctg", groupTop, boxed: true));
        items.Add(Text(1842, 12, 174, 108, "فئة", SimplifiedArabic, 14, true,
            FixedTextAlign.Center, FixedTextDirection.RightToLeft, FixedTextRole.GroupHeader, "name_ctg_t", groupTop, boxed: true));
        items.Add(Text(2075, 12, 302, 108, ArabicText.FormatSerial(family.Serial), SimplifiedArabic, 14, true,
            FixedTextAlign.Center, FixedTextDirection.LeftToRight, FixedTextRole.GroupHeader, "subcatg_sn", groupTop, boxed: true));
        items.Add(Text(2391, 12, 265, 108, "تسلسل", SimplifiedArabic, 14, true,
            FixedTextAlign.Center, FixedTextDirection.RightToLeft, FixedTextRole.GroupHeader, "subcatg_sn_t", groupTop, boxed: true));

        // Row 2: recom_by value (right aligned) beside ":بواسطة" at x=2405.
        items.Add(Text(818, 136, 1573, 108, family.RecommendedBy ?? string.Empty, SimplifiedArabic, 14, true,
            FixedTextAlign.Right, FixedTextDirection.Auto, FixedTextRole.GroupHeader, "subcatg_recom_by", groupTop));
        items.Add(Text(2405, 124, 256, 124, ":بواسطة", SimplifiedArabic, 14, true,
            FixedTextAlign.Right, FixedTextDirection.RightToLeft, FixedTextRole.GroupHeader, "text(header.1) recom label", groupTop));

        // Row 3: intro_by value beside ":بمعرفة"; date value at x=14 and its label at x=453.
        items.Add(Text(823, 256, 1563, 108, family.IntroducedBy ?? string.Empty, SimplifiedArabic, 14, true,
            FixedTextAlign.Right, FixedTextDirection.Auto, FixedTextRole.GroupHeader, "subcatg_intro_by", groupTop));
        items.Add(Text(2405, 248, 261, 124, ":بمعرفة", SimplifiedArabic, 14, true,
            FixedTextAlign.Right, FixedTextDirection.RightToLeft, FixedTextRole.GroupHeader, "text(header.1) intro label", groupTop));
        items.Add(Text(14, 256, 425, 108, family.IntroducedOn?.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) ?? string.Empty,
            SimplifiedArabic, 12, true, FixedTextAlign.Left, FixedTextDirection.LeftToRight,
            FixedTextRole.GroupHeader, "subcatg_intro_dt", groupTop));
        items.Add(Text(453, 256, 366, 108, ":تاريخ الادخال", SimplifiedArabic, 12, true,
            FixedTextAlign.Left, FixedTextDirection.RightToLeft, FixedTextRole.GroupHeader, "text(header.1) intro-date label", groupTop));
    }

    private static void AddDetail(
        List<FixedText> items,
        LegacyMainListFamily family,
        NameRecord name,
        int pageRowIndex,
        int familyNumber,
        bool firstPage,
        List<string> warnings)
    {
        var detailTop = Mm(HeaderBandUnits)
            + (firstPage ? Mm(GroupHeaderBandUnits) : 0)
            + pageRowIndex * Mm(DetailBandUnits);

        // column(band=detail alignment="1" x=9 y=4 height=112 width=2322)
        // Simplified Arabic -14 bold. The retrieve expression keeps five literal spaces.
        var printLine = NameFormatting.ComposePrintLine(name);
        items.Add(Text(
            9, 4, 2322, 112,
            printLine,
            SimplifiedArabic, 14, true, FixedTextAlign.Right, FixedTextDirection.Auto,
            FixedTextRole.DetailName, "compute_0005", detailTop));

        var estimated = EstimateTextWidthMm(printLine, 14);
        var available = Mm(2322);
        if (estimated > available)
        {
            warnings.Add(
                $"{family.CategoryCode}/{family.FamilyCode}: name {familyNumber} is about " +
                $"{estimated.ToString("0.0", CultureInfo.InvariantCulture)} mm wide but the recovered " +
                $"name column is {available.ToString("0.0", CultureInfo.InvariantCulture)} mm; " +
                "the record is printed, but the legacy column clips the overlong line.");
        }

        // compute(band=detail expression="cumulativeSum(1 for group 1)" x=2350 y=4 width=329)
        // Arial -12 bold. The expression is scoped to group 1, so the number restarts at 1 per family.
        items.Add(Text(
            2350, 4, 329, 112,
            familyNumber.ToString(CultureInfo.InvariantCulture),
            Arial, 12, true, FixedTextAlign.Right, FixedTextDirection.LeftToRight,
            FixedTextRole.DetailNumber, "compute(detail) cumulativeSum", detailTop));
    }

    private static void AddFooter(List<FixedText> items, int pageNumber)
    {
        // compute(band=footer expression="'صفحة ' + page()" x=14 y=4 height=80 width=567)
        // Text() measures its top from the content top, so express the footer band the same way.
        var footerTop = Page.ContentHeightMm - Mm(FooterBandUnits);
        items.Add(Text(
            14, 4, 567, 80,
            "صفحة " + pageNumber.ToString(CultureInfo.InvariantCulture),
            ArialArabic, 10, true, FixedTextAlign.Left, FixedTextDirection.RightToLeft,
            FixedTextRole.PageFooter, "compute(footer) page()", footerTop));
    }

    private static FixedText Text(
        double x,
        double y,
        double width,
        double height,
        string text,
        string fontFamily,
        double fontSizePt,
        bool bold,
        FixedTextAlign align,
        FixedTextDirection direction,
        FixedTextRole role,
        string? legacyObject = null,
        double top = 0,
        bool boxed = false)
        => new(
            text,
            Page.MarginLeftMm + Mm(x),
            Page.MarginTopMm + top + Mm(y),
            Mm(width),
            Mm(height),
            fontFamily,
            fontSizePt,
            bold,
            align,
            direction,
            role,
            legacyObject,
            boxed);

    private static void VerifyPage(
        List<FixedText> items,
        List<FixedRule> rules,
        LegacyMainListFamily family,
        int pageNumber)
    {
        const double epsilon = 0.001;
        var footerTop = Page.HeightMm - Page.MarginBottomMm - Mm(FooterBandUnits);

        foreach (var rule in rules)
        {
            if (rule.LeftMm < -epsilon ||
                rule.TopMm < -epsilon ||
                rule.LeftMm + rule.WidthMm > Page.WidthMm + epsilon ||
                rule.TopMm + rule.ThicknessMm > Page.HeightMm + epsilon)
            {
                throw new InvalidOperationException(
                    $"main-list page {pageNumber} ({family.CategoryCode}/{family.FamilyCode}) " +
                    $"places a recovered rule outside the A4 sheet");
            }
        }

        foreach (var item in items)
        {
            if (item.LeftMm < -epsilon ||
                item.TopMm < -epsilon ||
                item.LeftMm + item.WidthMm > Page.WidthMm + epsilon ||
                item.TopMm + item.HeightMm > Page.HeightMm + epsilon)
            {
                throw new InvalidOperationException(
                    $"main-list page {pageNumber} ({family.CategoryCode}/{family.FamilyCode}) " +
                    $"places '{item.LegacyObject ?? item.Text}' outside the A4 sheet: " +
                    $"left={item.LeftMm:0.###} top={item.TopMm:0.###} " +
                    $"width={item.WidthMm:0.###} height={item.HeightMm:0.###} mm");
            }

            if ((item.Role is FixedTextRole.DetailName or FixedTextRole.DetailNumber) &&
                item.TopMm + item.HeightMm > footerTop + epsilon)
            {
                throw new InvalidOperationException(
                    $"main-list page {pageNumber} ({family.CategoryCode}/{family.FamilyCode}) " +
                    $"places a detail row under the page footer: bottom={item.TopMm + item.HeightMm:0.###} mm, " +
                    $"footer top={footerTop:0.###} mm");
            }
        }
    }

    /// <summary>
    /// Conservative width estimate used only to warn about text that the recovered column will
    /// clip. It is never used to move, shrink or reflow the original geometry.
    /// </summary>
    public static double EstimateTextWidthMm(string text, double fontSizePt)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        var emMm = fontSizePt * 25.4 / 72.0;
        var em = 0d;
        foreach (var ch in text)
        {
            em += ch switch
            {
                ' ' => 0.28,
                '\t' => 1.12,
                >= '\u0600' and <= '\u06FF' => 0.55,
                >= '\u0750' and <= '\u077F' => 0.55,
                >= '\u08A0' and <= '\u08FF' => 0.55,
                >= '\uFB50' and <= '\uFEFF' => 0.55,
                >= '0' and <= '9' => 0.56,
                >= 'A' and <= 'Z' => 0.67,
                >= 'a' and <= 'z' => 0.52,
                _ => 0.5
            };
        }

        return em * emMm;
    }
}
