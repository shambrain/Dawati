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
        }
    }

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
