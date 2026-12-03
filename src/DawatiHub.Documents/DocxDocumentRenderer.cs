using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DawatiHub.Documents;

/// <summary>
/// Builds a real, editable .docx. Paragraphs carry <c>w:bidi</c>, runs carry
/// <c>w:rtl</c> plus a complex-script font, and tables carry <c>w:bidiVisual</c>,
/// so Word keeps correct Arabic order and lets the operator edit the result.
/// </summary>
public sealed class DocxDocumentRenderer
{
    private const double TwipsPerMm = 1440d / 25.4d;
    private const string FontName = "Arial";

    public void Render(DocumentModel model, string outputPath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var document = WordprocessingDocument.Create(outputPath, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();
        main.Document = new Document();
        var body = main.Document.AppendChild(new Body());

        for (var index = 0; index < model.Sections.Count; index++)
        {
            if (index > 0)
            {
                body.AppendChild(PageBreak());
            }

            foreach (var block in model.Sections[index].Blocks)
            {
                AppendBlock(body, block, model.Page);
            }
        }

        body.AppendChild(CreateSectionProperties(model.Page));
        main.Document.Save();
    }

    private static void AppendBlock(Body body, DocumentBlock block, PageSetup page)
    {
        switch (block)
        {
            case HeadingBlock heading:
                body.AppendChild(Paragraph(heading.Text, bold: true, sizeHalfPoints: heading.Level <= 1 ? 32 : 26, center: false));
                break;

            case ParagraphBlock paragraph:
                body.AppendChild(Paragraph(paragraph.Text, bold: false, sizeHalfPoints: paragraph.Secondary ? 18 : 21, center: false));
                break;

            case SpacerBlock:
                body.AppendChild(new Paragraph(new ParagraphProperties(new SpacingBetweenLines { Before = "0", After = "0" })));
                break;

            case TableBlock table:
                body.AppendChild(CreateTable(table, page));
                break;

            case LabelGridBlock grid:
                body.AppendChild(CreateLabelGrid(grid));
                break;

            case FixedPagesBlock fixedPages:
                AppendFixedPages(body, fixedPages);
                break;
        }
    }

    /// <summary>
    /// Places every recovered object in a page-anchored Word frame. This keeps the editable
    /// document at the original physical coordinates instead of rebuilding the report as a
    /// flowing table. Frame dimensions are exact; text overflow is reported by the layout builder.
    /// </summary>
    private static void AppendFixedPages(Body body, FixedPagesBlock block)
    {
        for (var pageIndex = 0; pageIndex < block.Pages.Count; pageIndex++)
        {
            var page = block.Pages[pageIndex];
            var firstElement = true;

            foreach (var rule in page.RuleList)
            {
                body.AppendChild(FixedRuleParagraph(
                    rule,
                    pageBreakBefore: pageIndex > 0 && firstElement));
                firstElement = false;
            }

            foreach (var item in page.Items)
            {
                body.AppendChild(FixedParagraph(
                    item,
                    pageBreakBefore: pageIndex > 0 && firstElement));
                firstElement = false;
            }
        }
    }

    /// <summary>
    /// The recovered group header rules are paragraph bottom borders in a one-twip frame. The
    /// border size is converted from the recovered 5-unit pen width to eighths of a point.
    /// </summary>
    private static Paragraph FixedRuleParagraph(FixedRule rule, bool pageBreakBefore)
    {
        var borderEighths = Math.Max(1, (int)Math.Round(rule.ThicknessMm / 25.4 * 72 * 8));
        var frame = new FrameProperties
        {
            Width = Twips(rule.WidthMm).ToString(System.Globalization.CultureInfo.InvariantCulture),
            Height = 1,
            X = Twips(rule.LeftMm).ToString(System.Globalization.CultureInfo.InvariantCulture),
            Y = Twips(rule.TopMm).ToString(System.Globalization.CultureInfo.InvariantCulture),
            HorizontalPosition = HorizontalAnchorValues.Page,
            VerticalPosition = VerticalAnchorValues.Page,
            Wrap = TextWrappingValues.None,
            HeightType = HeightRuleValues.Exact
        };

        var properties = new ParagraphProperties();
        if (pageBreakBefore)
        {
            properties.AppendChild(new PageBreakBefore());
        }

        properties.AppendChild(frame);
        properties.AppendChild(new ParagraphBorders(
            new BottomBorder
            {
                Val = BorderValues.Single,
                Size = (uint)borderEighths,
                Color = "000000",
                Space = 0
            }));
        properties.AppendChild(new SpacingBetweenLines
        {
            Before = "0",
            After = "0",
            Line = "1",
            LineRule = LineSpacingRuleValues.Exact
        });

        return new Paragraph(properties, new Run(new Text(string.Empty)));
    }

    private static Paragraph FixedParagraph(FixedText item, bool pageBreakBefore)
    {
        var font = LegacyMainListLayout.ResolveFont(item.FontFamily);
        var halfPoints = (int)Math.Round(item.FontSizePt * 2, MidpointRounding.AwayFromZero);
        var widthTwips = Twips(item.WidthMm);
        var heightTwips = Twips(item.HeightMm);

        var frame = new FrameProperties
        {
            Width = widthTwips.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Height = (uint)heightTwips,
            X = Twips(item.LeftMm).ToString(System.Globalization.CultureInfo.InvariantCulture),
            Y = Twips(item.TopMm).ToString(System.Globalization.CultureInfo.InvariantCulture),
            HorizontalPosition = HorizontalAnchorValues.Page,
            VerticalPosition = VerticalAnchorValues.Page,
            Wrap = TextWrappingValues.None,
            HeightType = HeightRuleValues.Exact
        };

        var properties = new ParagraphProperties();
        if (pageBreakBefore)
        {
            properties.AppendChild(new PageBreakBefore());
        }

        properties.AppendChild(frame);

        if (item.Direction == FixedTextDirection.RightToLeft)
        {
            properties.AppendChild(new BiDi());
        }

        // Six recovered group-header cells carry border="2" (a simple box). A full-height exact
        // line box makes Word's paragraph border enclose the same rectangle as the HTML item.
        if (item.Boxed)
        {
            properties.AppendChild(new ParagraphBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4, Color = "000000", Space = 0 },
                new LeftBorder { Val = BorderValues.Single, Size = 4, Color = "000000", Space = 0 },
                new BottomBorder { Val = BorderValues.Single, Size = 4, Color = "000000", Space = 0 },
                new RightBorder { Val = BorderValues.Single, Size = 4, Color = "000000", Space = 0 }));
            properties.AppendChild(new SpacingBetweenLines
            {
                Before = "0",
                After = "0",
                Line = heightTwips.ToString(System.Globalization.CultureInfo.InvariantCulture),
                LineRule = LineSpacingRuleValues.Exact
            });
        }
        else
        {
            // Word frames align text to the top. The recovered DataWindow centres a single line
            // in its object height, so add half of the remaining leading as before-spacing.
            var lineTwips = item.FontSizePt * 1.35 * 20;
            var before = Math.Max(0, (heightTwips - lineTwips) / 2);
            properties.AppendChild(new SpacingBetweenLines
            {
                Before = ((int)before).ToString(System.Globalization.CultureInfo.InvariantCulture),
                After = "0",
                Line = "240",
                LineRule = LineSpacingRuleValues.Auto
            });
        }

        properties.AppendChild(new Justification
        {
            Val = item.Align switch
            {
                FixedTextAlign.Left => JustificationValues.Left,
                FixedTextAlign.Right => JustificationValues.Right,
                _ => JustificationValues.Center
            }
        });

        var runProperties = new RunProperties(
            new RunFonts { Ascii = font, HighAnsi = font, ComplexScript = font },
            new Bold { Val = OnOffValue.FromBoolean(item.Bold) },
            new BoldComplexScript { Val = OnOffValue.FromBoolean(item.Bold) },
            new FontSize { Val = halfPoints.ToString(System.Globalization.CultureInfo.InvariantCulture) },
            new FontSizeComplexScript { Val = halfPoints.ToString(System.Globalization.CultureInfo.InvariantCulture) });

        if (item.Direction == FixedTextDirection.RightToLeft)
        {
            runProperties.AppendChild(new RightToLeftText());
            runProperties.AppendChild(new Languages { Bidi = "ar-SA" });
        }

        return new Paragraph(
            properties,
            new Run(runProperties, new Text(item.Text) { Space = SpaceProcessingModeValues.Preserve }));
    }

    private static int Twips(double millimetres) =>
        (int)Math.Round(millimetres * TwipsPerMm, MidpointRounding.AwayFromZero);

    private static Paragraph PageBreak()
        => new(new Run(new Break { Type = BreakValues.Page }));

    private static Paragraph Paragraph(
        string text,
        bool bold,
        int sizeHalfPoints,
        bool center,
        string? fontFamily = null,
        JustificationValues? justification = null)
    {
        var font = string.IsNullOrWhiteSpace(fontFamily) ? FontName : fontFamily;
        var properties = new ParagraphProperties(
            new BiDi(),
            new SpacingBetweenLines { Before = "40", After = "120" },
            new Justification { Val = justification ?? (center ? JustificationValues.Center : JustificationValues.Right) });

        var runProperties = new RunProperties(
            new RunFonts { Ascii = font, HighAnsi = font, ComplexScript = font },
            new Bold { Val = OnOffValue.FromBoolean(bold) },
            new FontSize { Val = sizeHalfPoints.ToString() },
            new FontSizeComplexScript { Val = sizeHalfPoints.ToString() },
            new RightToLeftText(),
            new Languages { Bidi = "ar-SA" });

        return new Paragraph(properties, new Run(runProperties, new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
    }

    private static Table CreateTable(TableBlock block, PageSetup page)
    {
        var table = new Table();
        var widths = block.ColumnWidthsMm is { Count: > 0 }
            ? block.ColumnWidthsMm.ToArray()
            : Enumerable.Repeat(page.ContentWidthMm / Math.Max(1, block.Headers.Count), block.Headers.Count).ToArray();

        table.AppendChild(new TableProperties(
            new TableWidth { Width = ((int)(page.ContentWidthMm * TwipsPerMm)).ToString(), Type = TableWidthUnitValues.Dxa },
            new TableLayout { Type = TableLayoutValues.Fixed },
            new BiDiVisual(),
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4, Color = "444444" },
                new BottomBorder { Val = BorderValues.Single, Size = 4, Color = "444444" },
                new LeftBorder { Val = BorderValues.Single, Size = 4, Color = "444444" },
                new RightBorder { Val = BorderValues.Single, Size = 4, Color = "444444" },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "444444" },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "444444" })));

        var grid = new TableGrid();
        foreach (var width in widths)
        {
            grid.AppendChild(new GridColumn { Width = ((int)(width * TwipsPerMm)).ToString() });
        }

        table.AppendChild(grid);

        var headerRow = new TableRow();
        for (var i = 0; i < block.Headers.Count; i++)
        {
            headerRow.AppendChild(CreateCell(block.Headers[i], widths[i], bold: true, shaded: true, sizeHalfPoints: 20));
        }

        table.AppendChild(headerRow);

        foreach (var row in block.Rows)
        {
            var tableRow = new TableRow();
            for (var i = 0; i < widths.Length; i++)
            {
                var value = i < row.Count ? row[i] : string.Empty;
                tableRow.AppendChild(CreateCell(value, widths[i], bold: false, shaded: false, sizeHalfPoints: 20));
            }

            table.AppendChild(tableRow);
        }

        return table;
    }

    private static TableCell CreateCell(string text, double widthMm, bool bold, bool shaded, int sizeHalfPoints)
    {
        var cellProperties = new TableCellProperties(
            new TableCellWidth { Width = ((int)(widthMm * TwipsPerMm)).ToString(), Type = TableWidthUnitValues.Dxa },
            new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Top });

        if (shaded)
        {
            cellProperties.AppendChild(new Shading { Val = ShadingPatternValues.Clear, Fill = "EEEEEE" });
        }

        var paragraph = Paragraph(text, bold, sizeHalfPoints, center: false);
        return new TableCell(cellProperties, paragraph);
    }

    private static Table CreateLabelGrid(LabelGridBlock grid)
    {
        var table = new Table();
        var totalWidth = grid.Columns * grid.CellWidthMm + Math.Max(0, grid.Columns - 1) * grid.GutterXMm;

        table.AppendChild(new TableProperties(
            new TableWidth { Width = ((int)(totalWidth * TwipsPerMm)).ToString(), Type = TableWidthUnitValues.Dxa },
            new TableLayout { Type = TableLayoutValues.Fixed },
            new BiDiVisual(),
            new TableCellMarginDefault(
                new TopMargin { Width = "40", Type = TableWidthUnitValues.Dxa },
                new StartMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                new BottomMargin { Width = "40", Type = TableWidthUnitValues.Dxa },
                new EndMargin { Width = "80", Type = TableWidthUnitValues.Dxa }),
            new TableBorders(
                new TopBorder { Val = BorderValues.Dashed, Size = 2, Color = "BBBBBB" },
                new BottomBorder { Val = BorderValues.Dashed, Size = 2, Color = "BBBBBB" },
                new LeftBorder { Val = BorderValues.Dashed, Size = 2, Color = "BBBBBB" },
                new RightBorder { Val = BorderValues.Dashed, Size = 2, Color = "BBBBBB" },
                new InsideHorizontalBorder { Val = BorderValues.Dashed, Size = 2, Color = "BBBBBB" },
                new InsideVerticalBorder { Val = BorderValues.Dashed, Size = 2, Color = "BBBBBB" })));

        var tableGrid = new TableGrid();
        for (var column = 0; column < grid.Columns; column++)
        {
            tableGrid.AppendChild(new GridColumn { Width = ((int)(grid.CellWidthMm * TwipsPerMm)).ToString() });
        }

        table.AppendChild(tableGrid);

        for (var row = 0; row < grid.Rows; row++)
        {
            var tableRow = new TableRow(new TableRowProperties(
                new TableRowHeight
                {
                    Val = (uint)(grid.CellHeightMm * TwipsPerMm),
                    HeightType = HeightRuleValues.Exact
                }));

            for (var column = 0; column < grid.Columns; column++)
            {
                var index = row * grid.Columns + column;
                var cell = index < grid.Cells.Count ? grid.Cells[index] : new LabelCell(string.Empty);

                var cellProperties = new TableCellProperties(
                    new TableCellWidth { Width = ((int)(grid.CellWidthMm * TwipsPerMm)).ToString(), Type = TableWidthUnitValues.Dxa },
                    new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center });

                var labelSize = (int)Math.Round((grid.FontSizePt ?? 11) * 2);
                var labelJustification = grid.Alignment switch
                {
                    "left" => JustificationValues.Left,
                    "center" => JustificationValues.Center,
                    _ => JustificationValues.Right
                };

                var paragraphs = new List<Paragraph>
                {
                    Paragraph(cell.Primary, bold: false, sizeHalfPoints: labelSize,
                              center: false, fontFamily: grid.FontFamily,
                              justification: labelJustification)
                };

                if (!string.IsNullOrEmpty(cell.Secondary))
                {
                    paragraphs.Add(Paragraph(cell.Secondary, bold: false, sizeHalfPoints: 16,
                                             center: false, fontFamily: grid.FontFamily,
                                             justification: labelJustification));
                }

                var tableCell = new TableCell(cellProperties);
                foreach (var paragraph in paragraphs)
                {
                    tableCell.AppendChild(paragraph);
                }

                tableRow.AppendChild(tableCell);
            }

            table.AppendChild(tableRow);
        }

        return table;
    }

    private static SectionProperties CreateSectionProperties(PageSetup page)
    {
        var section = new SectionProperties();

        section.AppendChild(new PageSize
        {
            Width = (uint)Math.Round(page.WidthMm * TwipsPerMm),
            Height = (uint)Math.Round(page.HeightMm * TwipsPerMm),
            Orient = page.Orientation == PageOrientation.Landscape
                ? PageOrientationValues.Landscape
                : PageOrientationValues.Portrait
        });

        section.AppendChild(new PageMargin
        {
            Top = (int)Math.Round(page.MarginTopMm * TwipsPerMm),
            Right = (uint)Math.Round(page.MarginRightMm * TwipsPerMm),
            Bottom = (int)Math.Round(page.MarginBottomMm * TwipsPerMm),
            Left = (uint)Math.Round(page.MarginLeftMm * TwipsPerMm),
            Header = 0,
            Footer = 0,
            Gutter = 0
        });

        return section;
    }
}
