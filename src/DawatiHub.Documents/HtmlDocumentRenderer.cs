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
        sb.Append("</style>\n</head>\n<body>\n");

        for (var index = 0; index < model.Sections.Count; index++)
        {
            var section = model.Sections[index];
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

    private static string Mm(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    public static string Escape(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
