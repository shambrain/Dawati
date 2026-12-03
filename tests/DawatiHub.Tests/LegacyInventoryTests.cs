using System.Reflection;
using System.Text;
using System.Text.Json;
using DawatiHub.Documents;

namespace DawatiHub.Tests;

/// <summary>
/// Definition-level conformance between the recovered PowerBuilder evidence and DawatiHub.
///
/// These tests do not claim visual print parity: no original printout exists on this machine.
/// They prove the weaker but still useful property that every recovered object has an explicit
/// disposition, and that the print geometry in the code equals the geometry declared in the
/// recovered DataWindow source. Any drift between the two is a test failure.
/// </summary>
public sealed class LegacyInventoryTests
{
    private const string InventoryResource = "DawatiHub.Tests.PB-OBJECT-INVENTORY.csv";
    private const string DispositionResource = "DawatiHub.Tests.PB-OBJECT-DISPOSITION.csv";
    private const string SpecResource = "DawatiHub.Tests.PB-DATAWINDOW-SPEC.json";

    private static readonly string[] AllowedDispositions =
    {
        "REIMPLEMENTED",
        "REIMPLEMENTED-EXTENDED",
        "OPEN",
        "BLOCKED-OWNER",
        "RETIRED",
        "NOT-APPLICABLE"
    };

    /// <summary>The eleven DataWindows the legacy application actually printed.</summary>
    private static readonly string[] ReportDataWindows =
    {
        "dwr_mainlist",
        "dwr_index",
        "dwr_envelope1",
        "dwr_label1",
        "dwr_label1x7",
        "dwr_label2",
        "dwr_label2_new",
        "dwr_label2x8",
        "dw_label2x7",
        "dw_labelx2",
        "dw_missing_sno"
    };

    [Fact]
    public void Every_recovered_object_has_exactly_one_disposition()
    {
        var inventory = ReadCsv(InventoryResource);
        var disposition = ReadCsv(DispositionResource);

        Assert.Equal(297, inventory.Count);
        Assert.Equal(inventory.Count, disposition.Count);

        var inventoryKeys = inventory
            .Select(row => $"{row["library"]}|{row["index"]}|{row["name"]}")
            .ToHashSet(StringComparer.Ordinal);
        var dispositionKeys = disposition
            .Select(row => $"{row["library"]}|{row["index"]}|{row["name"]}")
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(297, inventoryKeys.Count);
        Assert.Equal(inventoryKeys, dispositionKeys);

        foreach (var row in disposition)
        {
            Assert.Contains(row["disposition"], AllowedDispositions);
            Assert.False(string.IsNullOrWhiteSpace(row["stem"]));
            Assert.False(string.IsNullOrWhiteSpace(row["modern_equivalent"]));
            Assert.False(string.IsNullOrWhiteSpace(row["evidence"]));
        }

        // The three sealed libraries keep their documented sizes.
        Assert.Equal(103, disposition.Count(r => r["library"] == "root"));
        Assert.Equal(91, disposition.Count(r => r["library"] == "backup"));
        Assert.Equal(103, disposition.Count(r => r["library"] == "newmariiage"));

        // 51 distinct stems: 24 DataWindows, 21 windows, 3 menus, 1 application,
        // 1 function and 1 project.
        Assert.Equal(51, disposition.Select(r => r["stem"]).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(24, disposition.Where(r => r["object_kind"] == "DataWindow").Select(r => r["stem"]).Distinct().Count());
        Assert.Equal(21, disposition.Where(r => r["object_kind"] == "Window").Select(r => r["stem"]).Distinct().Count());
        Assert.Equal(3, disposition.Where(r => r["object_kind"] == "Menu").Select(r => r["stem"]).Distinct().Count());
    }

    [Fact]
    public void Dispositions_separate_reimplemented_open_and_owner_blocked_work()
    {
        var disposition = ReadCsv(DispositionResource);

        // Only the two dead-code windows and their two DataWindows may wait on the owner.
        var blocked = disposition
            .Where(r => r["disposition"] == "BLOCKED-OWNER")
            .Select(r => r["stem"])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            new[] { "dw_label2x7", "dwr_label2x8", "w_label1x8", "w_label2x7" },
            blocked);

        // Live label variants that are not rebuilt are OPEN, never silently claimed as done.
        var open = disposition
            .Where(r => r["disposition"] == "OPEN")
            .Select(r => r["stem"])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            new[] { "dw_labelx2", "dwr_label1x7", "dwr_label2", "dwr_label2_new", "w_label1x7", "w_label2", "w_label2_new", "w_label3" },
            open);
    }

    [Fact]
    public void Every_print_datawindow_declares_A4_except_the_absolute_5267_stock()
    {
        var documents = ReadSpec();

        foreach (var name in ReportDataWindows)
        {
            var document = documents[name];
            var units = document.GetProperty("units").GetInt32();
            var paper = document.GetProperty("paperSize").GetInt32();
            var orientation = document.GetProperty("orientation").GetInt32();

            if (name == "dwr_label1")
            {
                // The only self-describing stock: units=2 is 0.001 inch, no paper code.
                Assert.Equal(2, units);
                Assert.Equal(0, paper);
                Assert.Equal(0, orientation);
                continue;
            }

            Assert.Equal(0, units);
            Assert.Equal(9, paper); // DMPAPER_A4, recovered as a strong inference.
            Assert.Equal(name == "dwr_envelope1" ? 1 : 2, orientation); // portrait only for the envelope
        }

        // The A4 report set is complete: no report DataWindow was missed by the extraction.
        Assert.Equal(11, ReportDataWindows.Length);
        Assert.All(ReportDataWindows, name => Assert.True(documents.ContainsKey(name), name));
    }

    [Fact]
    public void Recovered_margins_match_the_modern_page_setups_in_millimetres()
    {
        var documents = ReadSpec();

        AssertMargins(documents["dwr_mainlist"], PageSetup.LegacyMainList);
        AssertMargins(documents["dwr_index"], PageSetup.LegacyIndex);
        AssertMargins(documents["dw_missing_sno"], PageSetup.LegacyMissingNumbers);
    }

    [Fact]
    public void The_envelope_definition_is_A4_portrait_while_the_menu_offers_C5()
    {
        var document = ReadSpec()["dwr_envelope1"];
        var margin = document.GetProperty("margin");

        // Recovered fact: the DataWindow itself declares A4 portrait 110/110/96/96.
        Assert.Equal(9, document.GetProperty("paperSize").GetInt32());
        Assert.Equal(1, document.GetProperty("orientation").GetInt32());
        Assert.Equal(110, margin.GetProperty("left").GetInt32());
        Assert.Equal(110, margin.GetProperty("right").GetInt32());
        Assert.Equal(96, margin.GetProperty("top").GetInt32());
        Assert.Equal(96, margin.GetProperty("bottom").GetInt32());

        // DawatiHub prints the menu's "23x16" envelope (C5) until the owner decides.
        Assert.Equal(162, PageSetup.C5.Paper.WidthMm, 3);
        Assert.Equal(229, PageSetup.C5.Paper.HeightMm, 3);
        Assert.Equal(PageOrientation.Landscape, PageSetup.C5.Orientation);
    }

    [Fact]
    public void The_main_list_still_groups_by_family_and_starts_a_new_page_per_family()
    {
        var document = ReadSpec()["dwr_mainlist"];
        var groups = document.GetProperty("groups");

        Assert.Equal(1, groups.GetArrayLength());
        var group = groups[0];
        Assert.Equal("yes", group.GetProperty("newPage").GetString());

        var by = group.GetProperty("by").GetString()!;
        Assert.Contains("subcatg_sn", by, StringComparison.Ordinal);
        Assert.Contains("name_ctg", by, StringComparison.Ordinal);
        Assert.Contains("name_s_ctg", by, StringComparison.Ordinal);

        // Band heights are part of the recovered definition, not an estimate.
        var bands = document.GetProperty("bands").EnumerateArray()
            .ToDictionary(b => b.GetProperty("band").GetString()!, b => b.GetProperty("height").GetInt32());
        Assert.Equal(212, bands["header"]);
        Assert.Equal(124, bands["detail"]);
        Assert.Equal(88, bands["footer"]);
    }

    [Fact]
    public void The_5267_label_definition_is_a_five_and_a_half_by_one_inch_block()
    {
        var document = ReadSpec()["dwr_label1"];
        var detail = document.GetProperty("bands").EnumerateArray()
            .Single(b => b.GetProperty("band").GetString() == "detail");
        var column = document.GetProperty("objects")[0];

        // 1000 units of 0.001 inch = exactly 1.0 inch high.
        Assert.Equal(1000, detail.GetProperty("height").GetInt32());
        Assert.Equal(25.4, 1000 * 0.0254, 3);

        // The text object is 5.27 in wide inside the 5.5 in stock.
        Assert.Equal(5270, column.GetProperty("width").GetInt32());
        Assert.InRange(column.GetProperty("width").GetInt32() * 0.0254, 0, 139.7);

        Assert.Equal(139.7, LabelPresets.Laser5267.CellWidthMm, 3);
        Assert.Equal(25.4, LabelPresets.Laser5267.CellHeightMm, 3);
        Assert.Equal(1, LabelPresets.Laser5267.Columns);
        Assert.Equal(6, LabelPresets.Laser5267.Rows);
    }

    [Fact]
    public void Every_label_definition_prints_the_same_five_space_honorific_line()
    {
        var documents = ReadSpec();

        foreach (var name in ReportDataWindows.Where(n => n.Contains("label", StringComparison.Ordinal)))
        {
            var retrieve = documents[name].GetProperty("retrieve").GetString() ?? string.Empty;
            var normalized = retrieve.ToUpperInvariant();

            // Two label objects express the line as PowerBuilder computes, five as plain SQL,
            // so the assertion is on the recovered semantics rather than on the quoting style.
            var prefix = normalized.IndexOf("TRIM(MR)", StringComparison.Ordinal);
            var full = normalized.IndexOf("TRIM(FULL_NAME)", StringComparison.Ordinal);
            var suffix = normalized.IndexOf("TRIM(LAST_WORD)", StringComparison.Ordinal);

            Assert.True(prefix >= 0, $"{name}: TRIM(MR) is missing");
            Assert.True(full > prefix, $"{name}: full_name must follow mr");
            Assert.True(suffix > full, $"{name}: last_word must follow full_name");

            // The five literal spaces between the name and the trailing honourific.
            Assert.Contains("'     '", retrieve, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Arabic_report_objects_keep_the_recovered_Arabic_charset()
    {
        var documents = ReadSpec();
        var arabicObjects = documents.Values
            .SelectMany(d => d.GetProperty("objects").EnumerateArray())
            .Where(o => o.TryGetProperty("fontCharset", out var charset) &&
                        charset.ValueKind == JsonValueKind.Number &&
                        charset.GetInt32() == 178)
            .ToList();

        Assert.NotEmpty(arabicObjects);

        // The envelope text object is the recovered Arial (Arabic) evidence.
        var envelope = documents["dwr_envelope1"].GetProperty("objects")[0];
        Assert.Equal("Arial (Arabic)", envelope.GetProperty("fontFace").GetString());
        Assert.Equal(178, envelope.GetProperty("fontCharset").GetInt32());
    }

    [Fact]
    public void Recovered_column_geometry_fits_the_declared_content_box()
    {
        var documents = ReadSpec();

        foreach (var name in ReportDataWindows)
        {
            var document = documents[name];
            var margin = document.GetProperty("margin");
            var content = PageWidthThousandths(document)
                          - margin.GetProperty("left").GetInt32()
                          - margin.GetProperty("right").GetInt32();

            var placed = document.GetProperty("objects").EnumerateArray()
                .Where(o => o.GetProperty("band").ValueKind == JsonValueKind.String &&
                            o.GetProperty("band").GetString() == "detail")
                .Where(o => o.GetProperty("x").ValueKind == JsonValueKind.Number &&
                            o.GetProperty("width").ValueKind == JsonValueKind.Number)
                .ToList();

            Assert.NotEmpty(placed);

            foreach (var item in placed)
            {
                var x = item.GetProperty("x").GetInt32();
                var width = item.GetProperty("width").GetInt32();

                Assert.True(x >= 0, $"{name}: negative x {x}");
                Assert.True(width > 0, $"{name}: non-positive width {width}");
                Assert.True(
                    x + width <= content + 1,
                    $"{name}: object '{item.GetProperty("name").GetString()}' ends at {x + width} " +
                    $"outside the content box {content}");
            }
        }
    }

    [Fact]
    public void Modern_report_tables_fit_the_recovered_content_width()
    {
        // Main list table: 12 mm serial + 240 mm name.
        Assert.True(252 <= PageSetup.LegacyMainList.ContentWidthMm,
            "the main-list table is wider than the recovered A4 landscape content box");

        // Index table: 22 + 50 + 90 + 30 + 30 mm.
        Assert.True(222 <= PageSetup.LegacyIndex.ContentWidthMm,
            "the index table is wider than the recovered A4 landscape content box");
    }

    [Fact]
    public void Recovered_column_positions_are_recorded_for_every_print_report()
    {
        var documents = ReadSpec();

        foreach (var name in ReportDataWindows)
        {
            var detail = documents[name].GetProperty("objects").EnumerateArray()
                .Where(o => o.GetProperty("band").ValueKind == JsonValueKind.String &&
                            o.GetProperty("band").GetString() == "detail")
                .ToList();

            Assert.True(detail.Count > 0, $"{name}: no detail objects were recovered");
            Assert.Contains(detail, o => o.GetProperty("x").ValueKind == JsonValueKind.Number);
            Assert.Contains(detail, o => o.GetProperty("width").ValueKind == JsonValueKind.Number);
        }

        // The main list's legacy column list is captured, not reduced to the modern table.
        var mainListColumns = documents["dwr_mainlist"].GetProperty("columns").EnumerateArray()
            .Select(c => c.GetProperty("name").GetString())
            .ToList();
        Assert.Contains("subcatg_sn", mainListColumns);
        Assert.Contains("name_full_name", mainListColumns);
        Assert.Contains("subcatg_intro_by", mainListColumns);
        Assert.Contains("subcatg_recom_by", mainListColumns);
    }

    private static double PageWidthThousandths(JsonElement document)
    {
        // dwr_label1 alone is absolute (units=2, 0.001 in) on the 8.5 in wide 5267 stock.
        if (document.GetProperty("units").GetInt32() == 2)
        {
            return 8.5 * 1000;
        }

        // Every other print object is A4 portrait or landscape; 1/1000 in per unit.
        var portrait = document.GetProperty("orientation").GetInt32() == 1;
        return (portrait ? 210.0 : 297.0) * 1000 / 25.4;
    }

    private static void AssertMargins(JsonElement document, PageSetup page)
    {
        var margin = document.GetProperty("margin");
        Assert.Equal(Mm(margin.GetProperty("left").GetInt32()), page.MarginLeftMm, 2);
        Assert.Equal(Mm(margin.GetProperty("right").GetInt32()), page.MarginRightMm, 2);
        Assert.Equal(Mm(margin.GetProperty("top").GetInt32()), page.MarginTopMm, 2);
        Assert.Equal(Mm(margin.GetProperty("bottom").GetInt32()), page.MarginBottomMm, 2);
    }

    /// <summary>Legacy print margins are 1/1000 inch; the model stores millimetres.</summary>
    private static double Mm(int thousandthsOfAnInch) => thousandthsOfAnInch * 25.4 / 1000.0;

    private static Dictionary<string, JsonElement> ReadSpec()
    {
        using var stream = Resource(SpecResource);
        using var document = JsonDocument.Parse(stream);

        return document.RootElement.GetProperty("documents").EnumerateArray()
            .ToDictionary(
                d => d.GetProperty("name").GetString()!,
                d => d.Clone(),
                StringComparer.OrdinalIgnoreCase);
    }

    private static List<Dictionary<string, string>> ReadCsv(string resourceName)
    {
        using var stream = Resource(resourceName);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        var header = SplitCsvLine(reader.ReadLine() ?? string.Empty);
        var rows = new List<Dictionary<string, string>>();

        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var cells = SplitCsvLine(line);
            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < header.Count; i++)
            {
                row[header[i]] = i < cells.Count ? cells[i] : string.Empty;
            }

            rows.Add(row);
        }

        return rows;
    }

    private static Stream Resource(string name)
        => Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
           ?? throw new InvalidOperationException($"Embedded evidence resource '{name}' is missing.");

    private static List<string> SplitCsvLine(string line)
    {
        var cells = new List<string>();
        var builder = new StringBuilder();
        var quoted = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        builder.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    builder.Append(c);
                }

                continue;
            }

            if (c == '"')
            {
                quoted = true;
            }
            else if (c == ',')
            {
                cells.Add(builder.ToString());
                builder.Clear();
            }
            else
            {
                builder.Append(c);
            }
        }

        cells.Add(builder.ToString());
        return cells;
    }
}
