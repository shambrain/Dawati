using System.Globalization;
using System.Net;
using System.Text;

namespace DawatiHub.Documents;

/// <summary>
/// Renders the canonical document model to HTML. Arabic is stored and emitted in
/// logical order; direction is delegated to the Unicode Bidirectional Algorithm via
/// <c>dir</c> and <c>unicode-bidi: plaintext</c>. Nothing is reversed or pre-shaped.
/// </summary>
public sealed class HtmlDocumentRenderer
{
    public string Render(DocumentModel model)
    {
        var sb = new StringBuilder();
        sb.Append("<!doctype html>\n<html dir=\"rtl\" lang=\"ar\">\n<head>\n<meta charset=\"utf-8\">\n");
        sb.Append("<title>").Append(Escape(model.Title)).Append("</title>\n");
        sb.Append("<style>\n");
        sb.Append("@page { size: ").Append(Mm(model.Page.WidthMm)).Append("mm ").Append(Mm(model.Page.HeightMm)).Append("mm; margin: 0; }\n");
        sb.Append("html, body { margin: 0; padding: 0; }\n");
        sb.Append("body { font-family: \"Segoe UI\", \"Arial\", sans-serif; font-size: 10.5pt; color: #111; }\n");
        sb.Append(".page { position: relative; box-sizing: border-box; overflow: hidden; page-break-after: always; break-after: page; }\n");
        sb.Append(".page:last-child { page-break-after: auto; break-after: auto; }\n");
        sb.Append(".page-inner { width: 100%; height: 100%; }\n");
        sb.Append("h1 { font-size: 16pt; margin: 0 0 3mm 0; }\n");
        sb.Append("h2 { font-size: 13pt; margin: 0 0 2mm 0; }\n");
        sb.Append("p { margin: 0 0 2mm 0; }\n");
        sb.Append("p.secondary { color: #555; font-size: 9pt; }\n");
        sb.Append("table { border-collapse: collapse; width: 100%; }\n");
        sb.Append("th, td { border: 0.25mm solid #444; padding: 1.4mm 2mm; text-align: start; vertical-align: top; }\n");
        sb.Append("th { background: #eee; font-weight: 600; }\n");
        sb.Append("td.name, th.name { unicode-bidi: plaintext; }\n");
        // A label sheet must sit at the same physical position whatever the UI language, so the
        // grid is anchored to the physical left/top of the printable area instead of the RTL
        // inline start. Printer-specific offsets are a calibration setting (see docs).
        sb.Append(".label-grid { border-collapse: collapse; table-layout: fixed; margin-left: 0; margin-right: auto; }\n");
        sb.Append(".label-grid td { border: 0.2mm dashed #bbb; padding: 1.2mm; vertical-align: middle; overflow: hidden; }\n");
        sb.Append(".label-primary { font-size: 11pt; unicode-bidi: plaintext; }\n");
        sb.Append(".label-secondary { font-size: 8pt; color: #444; unicode-bidi: plaintext; }\n");
        sb.Append(".envelope-name { font-size: 20pt; text-align: center; margin-top: 30mm; unicode-bidi: plaintext; }\n");
        // Fixed pages place recovered DataWindow objects by physical millimetres. The page has no
        // padding: each item already carries its paper-relative left/top. white-space:pre keeps
        // the five literal spaces in the legacy name expression and never rewraps a row.
        sb.Append(".fixed-page { padding: 0; background: #fff; }\n");
        sb.Append(".fixed-rule { position: absolute; }\n");
        sb.Append(".fixed-text { position: absolute; box-sizing: border-box; overflow: hidden; display: flex; align-items: center; line-height: 1.35; unicode-bidi: plaintext; white-space: pre; color: #000; }\n");
        sb.Append(".fixed-text > span { display: block; width: 100%; }\n");
        sb.Append("</style>\n</head>\n<body>\n");

        foreach (var section in model.Sections)
        {
            if (section.Blocks.Count == 1 && section.Blocks[0] is FixedPagesBlock fixedPages)
            {
                foreach (var page in fixedPages.Pages)
                {
                    RenderFixedPage(sb, model.Page, page);
                }

                continue;
            }

            if (section.Blocks.Any(b => b is FixedPagesBlock))
            {
                throw new InvalidOperationException(
                    "a fixed-page block cannot share a section with flowing blocks");
            }

            sb.Append("<section class=\"page\" style=\"width:").Append(Mm(model.Page.WidthMm))
              .Append("mm;height:").Append(Mm(model.Page.HeightMm))
              .Append("mm;padding:").Append(Mm(model.Page.MarginTopMm)).Append("mm ")
              .Append(Mm(model.Page.MarginRightMm)).Append("mm ")
              .Append(Mm(model.Page.MarginBottomMm)).Append("mm ")
              .Append(Mm(model.Page.MarginLeftMm)).Append("mm;\">\n<div class=\"page-inner\">\n");

            foreach (var block in section.Blocks)
            {
                RenderBlock(sb, block);
            }

            sb.Append("</div>\n</section>\n");
        }

        sb.Append("</body>\n</html>\n");
        return sb.ToString();
    }

    private static void RenderBlock(StringBuilder sb, DocumentBlock block)
    {
        switch (block)
        {
            case HeadingBlock heading:
            {
                var tag = heading.Level <= 1 ? "h1" : "h2";
                sb.Append('<').Append(tag).Append('>').Append(Escape(heading.Text)).Append("</").Append(tag).Append(">\n");
                break;
            }

            case ParagraphBlock paragraph:
                sb.Append("<p");
                if (paragraph.Secondary)
                {
                    sb.Append(" class=\"secondary\"");
                }

                sb.Append(" dir=\"auto\">").Append(Escape(paragraph.Text)).Append("</p>\n");
                break;

            case SpacerBlock spacer:
                sb.Append("<div style=\"height:").Append(Mm(spacer.HeightMm)).Append("mm\"></div>\n");
                break;

            case TableBlock table:
                RenderTable(sb, table);
                break;

            case LabelGridBlock grid:
                RenderLabelGrid(sb, grid);
                break;
        }
    }

    private static void RenderTable(StringBuilder sb, TableBlock table)
    {
        sb.Append("<table>\n");
        if (table.ColumnWidthsMm is { Count: > 0 })
        {
            sb.Append("<colgroup>");
            foreach (var width in table.ColumnWidthsMm)
            {
                sb.Append("<col style=\"width:").Append(Mm(width)).Append("mm\">");
            }

            sb.Append("</colgroup>\n");
        }

        sb.Append("<thead><tr>");
        foreach (var header in table.Headers)
        {
            sb.Append("<th>").Append(Escape(header)).Append("</th>");
        }

        sb.Append("</tr></thead>\n<tbody>\n");
        foreach (var row in table.Rows)
        {
            sb.Append("<tr>");
            for (var i = 0; i < row.Count; i++)
            {
                sb.Append("<td");
                if (i == row.Count - 1)
                {
                    sb.Append(" class=\"name\"");
                }

                sb.Append(" dir=\"auto\">").Append(Escape(row[i])).Append("</td>");
            }

            sb.Append("</tr>\n");
        }

        sb.Append("</tbody>\n</table>\n");
    }

    private static void RenderLabelGrid(StringBuilder sb, LabelGridBlock grid)
    {
        sb.Append("<table class=\"label-grid\" style=\"width:")
          .Append(Mm(grid.Columns * grid.CellWidthMm + Math.Max(0, grid.Columns - 1) * grid.GutterXMm))
          .Append("mm;\">\n");

        var typography = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(grid.FontFamily))
        {
            typography.Append("font-family:'")
                      .Append(grid.FontFamily.Replace("'", string.Empty))
                      .Append("','Segoe UI',sans-serif;");
        }

        if (grid.FontSizePt is { } size)
        {
            typography.Append("font-size:")
                      .Append(size.ToString("0.###", CultureInfo.InvariantCulture))
                      .Append("pt;");
        }

        if (grid.Alignment is "left" or "center" or "right")
        {
            typography.Append("text-align:").Append(grid.Alignment).Append(';');
        }

        for (var r = 0; r < grid.Rows; r++)
        {
            sb.Append("<tr>");
            for (var c = 0; c < grid.Columns; c++)
            {
                var index = r * grid.Columns + c;
                sb.Append("<td style=\"width:").Append(Mm(grid.CellWidthMm))
                  .Append("mm;height:").Append(Mm(grid.CellHeightMm)).Append("mm;\">");
                if (index < grid.Cells.Count)
                {
                    var cell = grid.Cells[index];
                    sb.Append("<div class=\"label-primary\" style=\"").Append(typography.ToString())
                      .Append("\" dir=\"auto\">").Append(Escape(cell.Primary)).Append("</div>");
                    if (!string.IsNullOrEmpty(cell.Secondary))
                    {
                        sb.Append("<div class=\"label-secondary\" dir=\"auto\">").Append(Escape(cell.Secondary)).Append("</div>");
                    }
                }

                sb.Append("</td>");
            }

            sb.Append("</tr>\n");
        }

        sb.Append("</table>\n");
    }

    private static void RenderFixedPage(StringBuilder sb, PageSetup page, FixedPage fixedPage)
    {
        sb.Append("<section class=\"page fixed-page\" style=\"width:").Append(Mm(page.WidthMm))
          .Append("mm;height:").Append(Mm(page.HeightMm)).Append("mm;\">\n");

        foreach (var rule in fixedPage.RuleList)
        {
            sb.Append("<div class=\"fixed-rule\" style=\"left:").Append(Mm(rule.LeftMm))
              .Append("mm;top:").Append(Mm(rule.TopMm))
              .Append("mm;width:").Append(Mm(rule.WidthMm))
              .Append("mm;height:").Append(Mm(rule.ThicknessMm))
              .Append("mm;background:").Append(rule.Color).Append(";\"></div>\n");
        }

        foreach (var item in fixedPage.Items)
        {
            var direction = item.Direction switch
            {
                FixedTextDirection.LeftToRight => "ltr",
                FixedTextDirection.RightToLeft => "rtl",
                _ => "auto"
            };

            var align = item.Align switch
            {
                FixedTextAlign.Left => "left",
                FixedTextAlign.Right => "right",
                _ => "center"
            };

            sb.Append("<div class=\"fixed-text\" dir=\"").Append(direction).Append("\" style=\"left:")
              .Append(Mm(item.LeftMm)).Append("mm;top:").Append(Mm(item.TopMm))
              .Append("mm;width:").Append(Mm(item.WidthMm)).Append("mm;height:").Append(Mm(item.HeightMm))
              .Append("mm;font-family:").Append(CssFontFamily(item.FontFamily))
              .Append(";font-size:").Append(item.FontSizePt.ToString("0.###", CultureInfo.InvariantCulture))
              .Append("pt;font-weight:").Append(item.Bold ? "700" : "400")
              .Append(";text-align:").Append(align).Append(';');
            if (item.Boxed)
            {
                sb.Append("border:0.2mm solid #000000;");
            }

            sb.Append("\"><span>").Append(Escape(item.Text)).Append("</span></div>\n");
        }

        sb.Append("</section>\n");
    }

    /// <summary>
    /// Keeps the recovered face first and names real installed fallbacks. The legacy
    /// <c>Arial (Arabic)</c> is a face alias, not a separately installed family; Arial is the
    /// documented fallback. Segoe UI is deliberately not used for print objects.
    /// </summary>
    private static string CssFontFamily(string family) => family switch
    {
        LegacyMainListLayout.ArialArabic => "'Arial (Arabic)', Arial, sans-serif",
        LegacyMainListLayout.SimplifiedArabic => "'Simplified Arabic', Arial, sans-serif",
        _ => "'" + family.Replace("'", string.Empty, StringComparison.Ordinal) + "', Arial, sans-serif"
    };

    private static string Mm(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    public static string Escape(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
