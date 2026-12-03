using System.Globalization;
using System.Text;
using System.Text.Json;

namespace DawatiHub.PrintCatalogue;

/// <summary>
/// Builds a readable catalogue from the recovered PowerBuilder DataWindow specification.
///
/// It is a structural transcription, not an interpretation: coordinates stay in the original
/// 1/1000-inch or 0.001-inch units, fonts and expressions are copied verbatim, and the catalogue
/// says explicitly where an original printout or an owner decision is still required.
///
/// Usage: PrintCatalogue &lt;spec.json&gt; &lt;output.md&gt; [output.json]
/// </summary>
public static class Program
{
    private static readonly string[] ReportDataWindows =
    {
        "dwr_mainlist", "dwr_index", "dwr_envelope1", "dwr_label1", "dwr_label1x7",
        "dwr_label2", "dwr_label2_new", "dwr_label2x8", "dw_label2x7", "dw_labelx2",
        "dw_missing_sno"
    };

    public static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("usage: PrintCatalogue <spec.json> <output.md> [output.json]");
            return 2;
        }

        var specPath = Path.GetFullPath(args[0]);
        var markdownPath = Path.GetFullPath(args[1]);
        var jsonPath = args.Length > 2 ? Path.GetFullPath(args[2]) : null;

        var specBytes = File.ReadAllBytes(specPath);
        var specHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(specBytes));
        using var stream = new MemoryStream(specBytes);
        using var document = JsonDocument.Parse(stream);
        var documents = document.RootElement.GetProperty("documents").EnumerateArray().ToList();

        var markdown = new StringBuilder();
        markdown.AppendLine("# Legacy print reference catalogue");
        markdown.AppendLine();
        markdown.AppendLine($"**Source:** `docs/PB-DATAWINDOW-SPEC.json` (recovered `.srd` source).");
        markdown.AppendLine($"**Source SHA-256:** `{specHash}`");
        markdown.AppendLine();
        markdown.AppendLine("Coordinates remain in the unit declared by each DataWindow. `units=2` is 1/1000 inch.");
        markdown.AppendLine("`units=0` is PowerBuilder units, **not** 1/1000 inch. For `dwr_mainlist` the 2679-unit");
        markdown.AppendLine("design width maps to the 289.13 mm printable width of the recovered A4 landscape page,");
        markdown.AppendLine("so 1 unit = 0.107925 mm and bands 212/380/124/88 become 22.88/41.011/13.383/9.497 mm.");
        markdown.AppendLine("They are **not** re-estimated from screenshots. Font faces, sizes, weights, charsets,");
        markdown.AppendLine("expressions and grouping are copied verbatim.");
        markdown.AppendLine();
        markdown.AppendLine("> **Status:** definition-level catalogue only. No original PowerBuilder printout is");
        markdown.AppendLine("> available on this machine, so visual/physical parity remains **BLOCKED**. The");
        markdown.AppendLine("> label stocks for most label DataWindows were selected in the printer driver, not in the");
        markdown.AppendLine("> PBL; that mapping needs the operator's original print samples.");
        markdown.AppendLine();

        markdown.AppendLine("## Recovered print DataWindows");
        markdown.AppendLine();
        markdown.AppendLine("| DataWindow | Units | Orientation | Paper | Margins L/R/T/B | Bands (h) | Group/new page |");
        markdown.AppendLine("|---|---:|---:|---:|---|---|---|");
        foreach (var name in ReportDataWindows)
        {
            var data = documents.FirstOrDefault(d => Name(d) == name);
            if (data.ValueKind == JsonValueKind.Undefined)
            {
                markdown.AppendLine($"| `{name}` | missing | | | | | |");
                continue;
            }

            var margin = data.GetProperty("margin");
            var bands = string.Join("; ", data.GetProperty("bands").EnumerateArray()
                .Select(b => $"{b.GetProperty("band").GetString()}={b.GetProperty("height").GetInt32()}"));
            var groups = data.GetProperty("groups").EnumerateArray().ToList();
            var groupText = groups.Count == 0
                ? "—"
                : string.Join("; ", groups.Select(g =>
                    $"newpage={g.GetProperty("newPage").GetString()} by={g.GetProperty("by").GetString()}"));

            markdown.AppendLine(
                $"| `{name}` | {data.GetProperty("units").GetInt32()} | " +
                $"{Orientation(data.GetProperty("orientation").GetInt32())} | " +
                $"{data.GetProperty("paperSize").GetInt32()} | " +
                $"{margin.GetProperty("left").GetInt32()}/{margin.GetProperty("right").GetInt32()}/" +
                $"{margin.GetProperty("top").GetInt32()}/{margin.GetProperty("bottom").GetInt32()} | " +
                $"{bands} | {groupText} |");
        }

        markdown.AppendLine();
        markdown.AppendLine("## Object geometry and typography");
        foreach (var name in ReportDataWindows)
        {
            var data = documents.FirstOrDefault(d => Name(d) == name);
            if (data.ValueKind == JsonValueKind.Undefined)
            {
                continue;
            }

            markdown.AppendLine();
            markdown.AppendLine($"### `{name}`");
            markdown.AppendLine();

            var columns = data.GetProperty("columns").EnumerateArray()
                .Select(c => $"`{c.GetProperty("name").GetString()}` ({c.GetProperty("type").GetString()})")
                .ToList();
            if (columns.Count > 0)
            {
                markdown.AppendLine("Columns: " + string.Join(", ", columns) + ".");
            }

            var retrieve = data.GetProperty("retrieve").GetString();
            if (!string.IsNullOrWhiteSpace(retrieve))
            {
                markdown.AppendLine();
                markdown.AppendLine("Retrieve expression (verbatim, truncated if very long):");
                markdown.AppendLine();
                markdown.AppendLine("```sql");
                markdown.AppendLine(retrieve.Length <= 1400 ? retrieve : retrieve[..1400] + " …");
                markdown.AppendLine("```");
            }

            markdown.AppendLine();
            markdown.AppendLine("| # | Object | Band | x | y | width | height | Font | Pt | Weight | Charset | Align |");
            markdown.AppendLine("|---:|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|");
            var index = 0;
            foreach (var item in data.GetProperty("objects").EnumerateArray())
            {
                index++;
                markdown.AppendLine(
                    $"| {index} | `{Value(item, "name")}` | {Value(item, "band")} | " +
                    $"{Number(item, "x")} | {Number(item, "y")} | {Number(item, "width")} | {Number(item, "height")} | " +
                    $"{Value(item, "fontFace")} | {Number(item, "fontHeight")} | {Number(item, "fontWeight")} | " +
                    $"{Number(item, "fontCharset")} | {Number(item, "alignment")} |");
            }
        }

        markdown.AppendLine();
        markdown.AppendLine("## Live label designs");
        markdown.AppendLine();
        markdown.AppendLine("| Design | Legacy object | Font | Size | Alignment | Status |");
        markdown.AppendLine("|---|---|---|---:|---|---|");
        markdown.AppendLine("| 5267 6-up | `dwr_label1` | Monotype Koufi | 20 pt | right | design implemented; stock absolute |");
        markdown.AppendLine("| Label 1x7 | `dwr_label1x7` | MCS Arafat S_U normal. | 24 pt | right | design implemented; stock owner-dependent |");
        markdown.AppendLine("| Label 2 | `dwr_label2` | MCS Arafat S_U normal. | 24 pt | right | design implemented; stock owner-dependent |");
        markdown.AppendLine("| Label 2 new | `dwr_label2_new` | Simplified Arabic | 23 pt | right | design implemented; stock owner-dependent |");
        markdown.AppendLine("| Label 3 (2-up) | `dw_labelx2` | Simplified Arabic | 14 pt | right | **BLOCKED-OWNER** — two compute objects and `rows_per_detail=2`; stock not recorded |");
        markdown.AppendLine("| 1x8 / 2x7 | `dwr_label2x8`, `dw_label2x7` | — | — | — | **dead code**; do not revive without owner confirmation |");
        markdown.AppendLine();
        markdown.AppendLine("## Font availability on the build host");
        markdown.AppendLine();
        markdown.AppendLine("| Font | Installed here |");
        markdown.AppendLine("|---|---|");
        markdown.AppendLine("| Monotype Koufi | **no** |");
        markdown.AppendLine("| MCS Arafat S_U normal. | **no** |");
        markdown.AppendLine("| Simplified Arabic | yes |");
        markdown.AppendLine("| Arial | yes |");
        markdown.AppendLine("| Segoe UI | yes |");
        markdown.AppendLine();
        markdown.AppendLine("The first two can therefore only be substituted on this machine. Exact glyph appearance");
        markdown.AppendLine("requires the original licensed fonts or an owner-approved substitute; this is an open");
        markdown.AppendLine("print-parity item, not a reason to change the stored font names.");
        markdown.AppendLine();
        markdown.AppendLine("## Still blocked");
        markdown.AppendLine();
        markdown.AppendLine("- No original PowerBuilder print preview, print job, `.psr`, `.prn` or scanned page is");
        markdown.AppendLine("  available on this machine.");
        markdown.AppendLine("- The physical label stock for `dwr_label1x7`, `dwr_label2`, `dwr_label2_new` and");
        markdown.AppendLine("  `dw_labelx2` was chosen in the printer driver at print time and is not recorded in the");
        markdown.AppendLine("  PBL. The operator must confirm which stock each live window used.");
        markdown.AppendLine("- Physical printer calibration and driver-specific offsets are untested.");
        markdown.AppendLine("- PDF copy/search still maps shaped Arabic glyphs to presentation forms; see");
        markdown.AppendLine("  `docs/PDF-ENGINE-DECISION.md` and `docs/PDF-TEXT-LAYER-DIAGNOSIS.md`.");

        Directory.CreateDirectory(Path.GetDirectoryName(markdownPath)!);
        File.WriteAllText(markdownPath, markdown.ToString(), new UTF8Encoding(false));

        if (jsonPath is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(jsonPath)!);
            File.WriteAllText(
                jsonPath,
                JsonSerializer.Serialize(new
                {
                    source = "docs/PB-DATAWINDOW-SPEC.json",
                    sourceSha256 = specHash,
                    reportDataWindows = ReportDataWindows,
                    documents
                }, new JsonSerializerOptions { WriteIndented = true }),
                new UTF8Encoding(false));
        }

        Console.WriteLine($"datawindows {documents.Count}");
        Console.WriteLine($"markdown    {markdownPath}");
        if (jsonPath is not null) Console.WriteLine($"json        {jsonPath}");
        return 0;
    }

    private static string Name(JsonElement document)
        => document.GetProperty("name").GetString() ?? string.Empty;

    private static string Orientation(int value) => value switch
    {
        1 => "portrait",
        2 => "landscape",
        _ => value.ToString(CultureInfo.InvariantCulture)
    };

    private static string Value(JsonElement item, string property)
        => item.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? "—"
            : "—";

    private static string Number(JsonElement item, string property)
        => item.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetInt32().ToString(CultureInfo.InvariantCulture)
            : "—";
}
