using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using DawatiHub.Application;
using DawatiHub.Documents;
using DawatiHub.Domain;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DawatiHub.Tests;

public sealed class DocumentTests
{
    private static FixedPagesBlock MainListBlock(DocumentModel model)
        => Assert.IsType<FixedPagesBlock>(Assert.Single(model.Sections[0].Blocks));

    private static IReadOnlyList<FixedText> DetailNames(FixedPagesBlock block)
        => block.Pages.SelectMany(p => p.Items).Where(i => i.Role == FixedTextRole.DetailName).ToList();

    private static IReadOnlyList<FixedText> DetailNames(FixedPage page)
        => page.Items.Where(i => i.Role == FixedTextRole.DetailName).ToList();

    private static IReadOnlyList<FixedText> DetailItems(FixedPagesBlock block)
        => block.Pages.SelectMany(p => p.Items)
            .Where(i => i.Role is FixedTextRole.DetailName or FixedTextRole.DetailNumber)
            .ToList();

    private static NameRecord TestName(
        string fullName,
        string prefix = "السيد/ ",
        string suffix = "المحترم")
        => new()
        {
            Id = Guid.NewGuid().ToString("N"),
            FamilyId = "test-family",
            FullName = fullName,
            Part1 = fullName,
            HonorificPrefix = prefix,
            HonorificSuffix = suffix
        };

    private static LegacyMainListFamily TestFamily(
        string categoryCode,
        string familyCode,
        double serial,
        IReadOnlyList<NameRecord> names)
        => new(categoryCode, familyCode, serial, "مصدر", "معرف", new DateOnly(2024, 1, 2), names, familyCode);

    private static LegacyMainListFamily FamilyWith(int nameCount, string code = "ع1", double serial = 1)
        => TestFamily(
            "أ",
            code,
            serial,
            Enumerable.Range(1, nameCount)
                .Select(i => TestName($"اسم {i:D5}"))
                .ToList());

    private static FixedPagesBlock BuildBlock(int nameCount)
        => LegacyMainListLayout.Build(
            new[] { FamilyWith(nameCount) },
            new DateOnly(2026, 12, 3));

    private static DocumentModel MainListModel(int nameCount)
        => new(
            "التقرير الرئيسي",
            PageSetup.LegacyMainList,
            new[]
            {
                new DocumentSection(new DocumentBlock[] { BuildBlock(nameCount) })
            });

    private static string DetailText(FixedPagesBlock block, int index)
        => DetailNames(block)[index].Text;

    private static DocumentModel SampleDocument() => new(
        "كشف الأسماء",
        PageSetup.A4Portrait,
        new[]
        {
            new DocumentSection(new DocumentBlock[]
            {
                new HeadingBlock("كشف الأسماء"),
                new ParagraphBlock("السيد/ أحمد محمد علي     المحترم"),
                new TableBlock(
                    new[] { "ت", "الاسم" },
                    new[] { (IReadOnlyList<string>)new[] { "1", "السيد/ أحمد محمد علي     المحترم" } },
                    new[] { 12d, 160d })
            })
        });

    [Fact]
    public void Html_renderer_emits_true_RTL_page_geometry_and_logical_Arabic()
    {
        var html = new HtmlDocumentRenderer().Render(SampleDocument());

        Assert.Contains("dir=\"rtl\"", html);
        Assert.Contains("size: 210mm 297mm", html);
        Assert.Contains("unicode-bidi: plaintext", html);
        Assert.Contains("السيد/ أحمد محمد علي     المحترم", html);
        Assert.False(html.Contains('\u202E'));
        Assert.False(html.Contains('\u202D'));
    }

    [Fact]
    public void Html_renderer_uses_physical_millimetres_for_a_landscape_page()
    {
        var model = new DocumentModel(
            "الفهرس",
            PageSetup.LegacyMainList,
            new[] { new DocumentSection(new DocumentBlock[] { new ParagraphBlock("نص") }) });

        var html = new HtmlDocumentRenderer().Render(model);

        Assert.Contains("size: 297mm 210mm", html);
        Assert.Contains("padding:2.44mm 2.79mm 2.44mm 5.08mm", html);
    }

    [Fact]
    public void Legacy_report_margins_keep_the_recovered_left_right_top_bottom_order()
    {
        // Recovered print properties are recorded as L / R / T / B in 1/1000 inch
        // (docs/intake/POWERBUILDER-RECOVERY.md section 5). PageSetup stores
        // top, right, bottom, left, so this test pins the re-ordering explicitly.
        var main = PageSetup.LegacyMainList;
        Assert.Equal(2.44, main.MarginTopMm, 2);    // 96
        Assert.Equal(2.79, main.MarginRightMm, 2);  // 110
        Assert.Equal(2.44, main.MarginBottomMm, 2); // 96
        Assert.Equal(5.08, main.MarginLeftMm, 2);   // 200

        var index = PageSetup.LegacyIndex;
        Assert.Equal(2.44, index.MarginTopMm, 2);    // 96
        Assert.Equal(2.79, index.MarginRightMm, 2);  // 110
        Assert.Equal(2.44, index.MarginBottomMm, 2); // 96
        Assert.Equal(10.16, index.MarginLeftMm, 2);  // 400

        var missing = PageSetup.LegacyMissingNumbers;
        Assert.Equal(2.44, missing.MarginTopMm, 2);    // 96
        Assert.Equal(2.79, missing.MarginRightMm, 2);  // 110
        Assert.Equal(2.44, missing.MarginBottomMm, 2); // 96
        Assert.Equal(2.79, missing.MarginLeftMm, 2);   // 110
    }

    [Fact]
    public void Html_renderer_escapes_content_instead_of_injecting_markup()
    {
        var model = new DocumentModel(
            "<script>",
            PageSetup.A4Portrait,
            new[] { new DocumentSection(new DocumentBlock[] { new ParagraphBlock("<b>اسم</b>") }) });

        var html = new HtmlDocumentRenderer().Render(model);

        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("&lt;b&gt;اسم&lt;/b&gt;", html);
    }

    [Fact]
    public void Docx_renderer_writes_RTL_paragraph_and_run_properties_and_physical_page_size()
    {
        var path = Path.Combine(Path.GetTempPath(), "dawati-tests", Guid.NewGuid().ToString("N") + ".docx");
        try
        {
            new DocxDocumentRenderer().Render(SampleDocument(), path);

            using var document = WordprocessingDocument.Open(path, false);
            var body = document.MainDocumentPart!.Document!.Body!;

            Assert.NotEmpty(body.Descendants<BiDi>());
            Assert.NotEmpty(body.Descendants<RightToLeftText>());
            Assert.NotEmpty(body.Descendants<BiDiVisual>());

            var pageSize = body.Descendants<PageSize>().Single();
            Assert.Equal(11906u, pageSize.Width!.Value);
            Assert.Equal(16838u, pageSize.Height!.Value);

            var text = string.Concat(body.Descendants<Text>().Select(t => t.Text));
            Assert.Contains("السيد/ أحمد محمد علي     المحترم", text);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Docx_renderer_writes_a_landscape_section_for_the_legacy_main_list()
    {
        var path = Path.Combine(Path.GetTempPath(), "dawati-tests", Guid.NewGuid().ToString("N") + ".docx");
        try
        {
            var model = new DocumentModel(
                "كشف الأسماء",
                PageSetup.LegacyMainList,
                new[] { new DocumentSection(new DocumentBlock[] { new ParagraphBlock("نص") }) });

            new DocxDocumentRenderer().Render(model, path);

            using var document = WordprocessingDocument.Open(path, false);
            var pageSize = document.MainDocumentPart!.Document!.Body!.Descendants<PageSize>().Single();

            Assert.Equal(16838u, pageSize.Width!.Value);
            Assert.Equal(11906u, pageSize.Height!.Value);
            Assert.Equal(PageOrientationValues.Landscape, pageSize.Orient!.Value);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task Main_list_report_contains_one_fixed_page_per_selected_family()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var first = await test.CreateFamilyAsync(category.Id, "الأولى", 1);
        var second = await test.CreateFamilyAsync(category.Id, "الثانية", 2);
        await test.CreateNameAsync(first.Id, "أحمد علي", "أحمد", "علي");
        await test.CreateNameAsync(second.Id, "سعيد علي", "سعيد", "علي");

        await test.Selection.SelectFamilyAsync(first.Id, true);
        await test.Selection.SelectFamilyAsync(second.Id, true);

        var reports = new ReportService(test.Store, test.Clock);
        var model = await reports.BuildAsync(new ReportRequest(ReportType.MainList));

        var block = Assert.IsType<FixedPagesBlock>(Assert.Single(model.Sections[0].Blocks));
        Assert.Equal(2, block.Pages.Count);
        Assert.Equal(2, block.RecordCount);
        Assert.Equal(297, model.Page.WidthMm);
        Assert.Equal(210, model.Page.HeightMm);
    }

    [Fact]
    public async Task Main_list_report_is_empty_and_explicit_when_nothing_is_selected()
    {
        await using var test = await TestStore.CreateAsync();
        var reports = new ReportService(test.Store);

        var model = await reports.BuildAsync(new ReportRequest(ReportType.MainList));

        Assert.Single(model.Sections);
        Assert.Contains(model.Sections[0].Blocks, b => b is ParagraphBlock);
    }

    [Fact]
    public async Task Missing_number_report_lists_interior_gaps()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        await test.CreateFamilyAsync(category.Id, "أ", 1);
        await test.CreateFamilyAsync(category.Id, "ب", 3);

        var reports = new ReportService(test.Store);
        var model = await reports.BuildAsync(new ReportRequest(ReportType.MissingNumbers));
        var table = Assert.IsType<TableBlock>(model.Sections[0].Blocks.Last());

        Assert.Single(table.Rows);
        Assert.Contains("2", table.Rows[0][3]);
    }

    [Fact]
    public async Task Missing_number_report_flags_a_trailing_gap_caused_by_duplicates()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        await test.CreateFamilyAsync(category.Id, "أ", 1);
        await test.CreateFamilyAsync(category.Id, "ب", 1);
        await test.CreateFamilyAsync(category.Id, "ج", 1);

        var reports = new ReportService(test.Store);
        var model = await reports.BuildAsync(new ReportRequest(ReportType.MissingNumbers));
        var table = Assert.IsType<TableBlock>(model.Sections[0].Blocks.Last());

        Assert.Equal("2", table.Rows[0][5]);
        Assert.Contains("1", table.Rows[0][4]);
    }

    [Fact]
    public async Task Label_report_uses_the_exact_5267_stock_geometry()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        await test.CreateNameAsync(family.Id, "أحمد علي", "أحمد", "علي");
        await test.Selection.SelectFamilyAsync(family.Id, true);

        var reports = new ReportService(test.Store);
        var model = await reports.BuildAsync(new ReportRequest(ReportType.Labels, null, "laser-5267"));
        var grid = Assert.IsType<LabelGridBlock>(model.Sections[0].Blocks.Single());

        Assert.Equal(6, grid.Rows);
        Assert.Equal(1, grid.Columns);
        Assert.Equal(139.7, grid.CellWidthMm);
        Assert.Equal(25.4, grid.CellHeightMm);
        Assert.Equal(279.4, model.Page.HeightMm);

        // The label prints the legacy single line, including the five literal spaces before the
        // trailing honorific. It must not be split into two fields.
        Assert.Single(grid.Cells);
        Assert.Equal("السيد/ أحمد علي     المحترم", grid.Cells[0].Primary);
        Assert.Null(grid.Cells[0].Secondary);
    }

    [Fact]
    public void Label_designs_expose_only_the_live_recovered_variants()
    {
        Assert.Equal(
            new[] { "laser-5267", "label-1x7", "label-2", "label-2-new" },
            LabelDesigns.Live.Select(d => d.Key).ToArray());

        Assert.Equal("Monotype Koufi", LabelDesigns.ByKey("laser-5267").FontFamily);
        Assert.Equal(20, LabelDesigns.ByKey("laser-5267").FontSizePt);
        Assert.Equal("MCS Arafat S_U normal.", LabelDesigns.ByKey("label-1x7").FontFamily);
        Assert.Equal(24, LabelDesigns.ByKey("label-1x7").FontSizePt);
        Assert.Equal("Simplified Arabic", LabelDesigns.ByKey("label-2-new").FontFamily);
        Assert.Equal(23, LabelDesigns.ByKey("label-2-new").FontSizePt);

        // dw_labelx2 has two compute objects and rows_per_detail=2; its stock is not recorded.
        Assert.DoesNotContain(LabelDesigns.Live, d => d.LegacyObject == "dw_labelx2");
    }

    [Fact]
    public async Task Label_design_fonts_reach_the_html_and_the_docx()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        await test.CreateNameAsync(family.Id, "أحمد علي", "أحمد", "علي");
        await test.Selection.SelectFamilyAsync(family.Id, true);

        var reports = new ReportService(test.Store);
        var model = await reports.BuildAsync(
            new ReportRequest(ReportType.Labels, null, "laser-5267", "label-1x7"));

        var grid = Assert.IsType<LabelGridBlock>(model.Sections[0].Blocks.Single());
        Assert.Equal("MCS Arafat S_U normal.", grid.FontFamily);
        Assert.Equal(24, grid.FontSizePt);

        var html = new HtmlDocumentRenderer().Render(model);
        Assert.Contains("font-family:'MCS Arafat S_U normal.'", html);
        Assert.Contains("font-size:24pt", html);

        var path = Path.Combine(Path.GetTempPath(), "dawati-tests", Guid.NewGuid().ToString("N") + ".docx");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            new DocxDocumentRenderer().Render(model, path);
            using var document = WordprocessingDocument.Open(path, false);
            var xml = document.MainDocumentPart!.Document?.OuterXml ?? string.Empty;

            Assert.Contains("MCS Arafat S_U normal.", xml);
            Assert.Contains("w:val=\"48\"", xml);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task Label_report_paginates_six_per_page_for_the_5267_block()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        for (var i = 1; i <= 7; i++)
        {
            await test.CreateNameAsync(family.Id, $"اسم {i}", $"اسم{i}");
        }

        await test.Selection.SelectFamilyAsync(family.Id, true);

        var reports = new ReportService(test.Store);
        var model = await reports.BuildAsync(new ReportRequest(ReportType.Labels, null, "laser-5267"));

        Assert.Equal(2, model.Sections.Count);

        var first = Assert.IsType<LabelGridBlock>(model.Sections[0].Blocks.Single());
        var second = Assert.IsType<LabelGridBlock>(model.Sections[1].Blocks.Single());
        Assert.Equal(6, first.Cells.Count);
        Assert.Single(second.Cells);
    }

    [Fact]
    public async Task Envelope_report_uses_the_legacy_single_print_line()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "عائلة", 1);
        await test.CreateNameAsync(family.Id, "أحمد علي", "أحمد", "علي");
        await test.Selection.SelectFamilyAsync(family.Id, true);

        var reports = new ReportService(test.Store);
        var model = await reports.BuildAsync(new ReportRequest(ReportType.Envelope));

        var paragraphs = model.Sections
            .SelectMany(s => s.Blocks)
            .OfType<ParagraphBlock>()
            .ToArray();

        Assert.Single(paragraphs);
        Assert.Equal("السيد/ أحمد علي     المحترم", paragraphs[0].Text);
    }

    [Fact]
    public void Label_grid_is_anchored_to_the_physical_page_edge_not_the_rtl_inline_start()
    {
        var model = new DocumentModel(
            "ملصقات",
            new PageSetup(PaperSize.LaserAddress5267, PageOrientation.Portrait, 10, 10, 10, 10),
            new[]
            {
                new DocumentSection(new DocumentBlock[]
                {
                    new LabelGridBlock(
                        new[] { new LabelCell("السيد/ أحمد علي     المحترم", string.Empty) },
                        1,
                        6,
                        139.7,
                        25.4)
                })
            });

        var html = new HtmlDocumentRenderer().Render(model);

        // A label sheet must print at the same physical position in Arabic and English.
        Assert.Contains("margin-left: 0; margin-right: auto", html);
        Assert.Contains("width:139.7mm", html);
    }

    [Fact]
    public async Task Pdf_export_produces_a_real_pdf_when_Edge_is_available()
    {
        var exporter = new EdgePdfExporter();
        var path = Path.Combine(Path.GetTempPath(), "dawati-tests", Guid.NewGuid().ToString("N") + ".pdf");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        try
        {
            var html = new HtmlDocumentRenderer().Render(SampleDocument());
            await exporter.ExportAsync(html, path);

            Assert.True(File.Exists(path));
            var bytes = await File.ReadAllBytesAsync(path);
            Assert.True(bytes.Length > 1000);
            Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Label_stock_catalogue_preserves_every_legacy_definition()
    {
        // pblab60.ini contains 97 stock sections plus the [labels] index.
        Assert.Equal(97, LabelStockCatalog.All.Count);

        // Decoded geometry: 20 stocks sum to exactly A4 and 39 to exactly US Letter.
        Assert.Equal(20, LabelStockCatalog.All.Count(s => s.IsA4));
        Assert.Equal(39, LabelStockCatalog.All.Count(s => s.IsLetter));

        // Continuous tractor-feed stock is preserved but cannot be a page preset.
        Assert.Equal(36, LabelStockCatalog.Continuous.Count);
        Assert.All(LabelStockCatalog.Valid, s => Assert.True(s.IsA4 || s.IsLetter));
    }

    [Fact]
    public void Label_stock_catalogue_flags_the_two_defective_A4_definitions_and_never_offers_them()
    {
        var defective = LabelStockCatalog.DefectiveA4.Select(s => s.Name).OrderBy(n => n).ToArray();

        Assert.Equal(2, defective.Length);
        Assert.Contains(defective, n => n.Contains("L7164", StringComparison.Ordinal));
        Assert.Contains(defective, n => n.Contains("L7656", StringComparison.Ordinal));

        // L7164 is 1.2 mm short of A4 height, L7656 is 50 mm too wide: both are legacy defects.
        var l7164 = LabelStockCatalog.All.Single(s => s.Name.Contains("L7164", StringComparison.Ordinal));
        Assert.Equal(210, l7164.SheetWMm, 1);
        Assert.Equal(295.8, l7164.SheetHMm, 1);

        var l7656 = LabelStockCatalog.All.Single(s => s.Name.Contains("L7656", StringComparison.Ordinal));
        Assert.True(l7656.SheetWMm > 210, "L7656 must be recorded as wider than A4");

        // A defective stock must not reach the preset list the UI offers.
        Assert.DoesNotContain(LabelPresets.All, p => p.Key == l7164.Key);
        Assert.DoesNotContain(LabelPresets.All, p => p.Key == l7656.Key);
    }

    [Fact]
    public void Every_legacy_label_preset_fits_its_declared_sheet()
    {
        foreach (var preset in LabelPresets.All)
        {
            var usedWidth = preset.Page.MarginLeftMm + preset.Page.MarginRightMm
                + preset.Columns * preset.CellWidthMm + (preset.Columns - 1) * preset.GutterXMm;
            var usedHeight = preset.Page.MarginTopMm + preset.Page.MarginBottomMm
                + preset.Rows * preset.CellHeightMm + (preset.Rows - 1) * preset.GutterYMm;

            Assert.True(usedWidth <= preset.Page.WidthMm + 0.5,
                $"{preset.DisplayName} needs {usedWidth:0.##} mm width on a {preset.Page.WidthMm:0.##} mm sheet");
            Assert.True(usedHeight <= preset.Page.HeightMm + 0.5,
                $"{preset.DisplayName} needs {usedHeight:0.##} mm height on a {preset.Page.HeightMm:0.##} mm sheet");
        }
    }

    [Fact]
    public void The_5267_stock_keeps_the_legacy_ini_geometry_and_the_legacy_block_is_separate()
    {
        var stock = LabelStockCatalog.Find("Laser Address 0.50 x 1.75 5267")!;

        Assert.Equal(4, stock.Columns);
        Assert.Equal(20, stock.Rows);
        Assert.Equal(44.45, stock.WidthMm, 2);
        Assert.Equal(12.7, stock.HeightMm, 2);
        Assert.Equal(7.95, stock.GutterXMm, 2);
        Assert.True(stock.IsLetter);
        Assert.Equal(215.9, stock.SheetWMm, 1);
        Assert.Equal(279.4, stock.SheetHMm, 1);

        // The DataWindow printed a 6-up 5.5 x 1.0 inch block on this paper; that block and the
        // stock's own 4 x 20 grid are two different things and both are preserved.
        var legacyBlock = LabelPresets.ByKey("laser-5267");
        Assert.Equal(1, legacyBlock.Columns);
        Assert.Equal(6, legacyBlock.Rows);
        Assert.Equal(139.7, legacyBlock.CellWidthMm, 2);
        Assert.Equal(25.4, legacyBlock.CellHeightMm, 2);

        var stockPreset = LabelPresets.ByKey(stock.Key);
        Assert.Equal(4, stockPreset.Columns);
        Assert.Equal(20, stockPreset.Rows);
        Assert.Equal(215.9, stockPreset.Page.WidthMm, 1);
    }

    [Fact]
    public async Task Pdf_page_box_is_exactly_A4_in_points()
    {
        var exporter = new EdgePdfExporter();
        var path = Path.Combine(Path.GetTempPath(), "dawati-tests",
            Guid.NewGuid().ToString("N") + ".pdf");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        try
        {
            await exporter.ExportAsync(new HtmlDocumentRenderer().Render(SampleDocument()), path);
            var bytes = await File.ReadAllBytesAsync(path);

            // 210 x 297 mm = 595.28 x 841.89 pt. Measuring the real page box proves the export
            // did not fall back to Letter (612 x 792 pt) or a screen-sized page.
            Assert.True(
                PdfTextLayer.HasMediaBox(bytes, 595.28, 841.89),
                "the PDF page box is not A4 portrait");
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    // ------------------------------------------------------------------------------------
    // dwr_mainlist: fixed-coordinate replication, pagination and completeness
    // ------------------------------------------------------------------------------------

    [Fact]
    public void Main_list_constants_come_from_the_recovered_dwr_mainlist_spec()
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("DawatiHub.Tests.PB-DATAWINDOW-SPEC.json")
            ?? throw new InvalidOperationException("the recovered DataWindow spec is not embedded");
        using var document = JsonDocument.Parse(stream);
        var spec = document.RootElement.GetProperty("documents").EnumerateArray()
            .Single(d => d.GetProperty("name").GetString() == "dwr_mainlist");

        Assert.Equal(0, spec.GetProperty("units").GetInt32());
        Assert.Equal(2, spec.GetProperty("orientation").GetInt32());
        Assert.Equal(9, spec.GetProperty("paperSize").GetInt32());

        var margin = spec.GetProperty("margin");
        Assert.Equal(200, margin.GetProperty("left").GetInt32());
        Assert.Equal(110, margin.GetProperty("right").GetInt32());
        Assert.Equal(96, margin.GetProperty("top").GetInt32());
        Assert.Equal(96, margin.GetProperty("bottom").GetInt32());

        var bands = spec.GetProperty("bands").EnumerateArray()
            .ToDictionary(b => b.GetProperty("band").GetString()!, b => b.GetProperty("height").GetInt32());
        Assert.Equal(212, bands["header"]);
        Assert.Equal(124, bands["detail"]);
        Assert.Equal(88, bands["footer"]);

        var group = spec.GetProperty("groups").EnumerateArray().Single();
        Assert.Equal(380, group.GetProperty("headerHeight").GetInt32());
        Assert.Equal("yes", group.GetProperty("newPage").GetString());
        Assert.Contains("subcatg_sn", group.GetProperty("by").GetString());
        Assert.Contains("name_ctg", group.GetProperty("by").GetString());
        Assert.Contains("name_s_ctg", group.GetProperty("by").GetString());

        var retrieve = spec.GetProperty("retrieve").GetString()!;
        Assert.Contains("name", retrieve);
        Assert.Contains("mark", retrieve);
        Assert.Contains("ORDER(NAME=\"subcatg.sn\"", retrieve);
        Assert.Contains("ORDER(NAME=\"name.ctg\"", retrieve);
        Assert.Contains("ORDER(NAME=\"name.s_ctg\"", retrieve);
        Assert.Contains("ORDER(NAME=\"name.full_name\"", retrieve);

        var objects = spec.GetProperty("objects").EnumerateArray().ToList();
        var title = objects.Single(o => o.GetProperty("text").GetString() == "التقرير الرئيسي");
        Assert.Equal(1079, title.GetProperty("x").GetInt32());
        Assert.Equal(104, title.GetProperty("y").GetInt32());
        Assert.Equal(1408, title.GetProperty("width").GetInt32());
        Assert.Equal(96, title.GetProperty("height").GetInt32());
        Assert.Equal("Arial (Arabic)", title.GetProperty("fontFace").GetString());
        Assert.Equal(-16, title.GetProperty("fontHeight").GetInt32());
        Assert.Equal(700, title.GetProperty("fontWeight").GetInt32());
        Assert.Equal(2, title.GetProperty("alignment").GetInt32());

        var name = objects.Single(o => o.GetProperty("name").GetString() == "compute_0005");
        Assert.Equal(9, name.GetProperty("x").GetInt32());
        Assert.Equal(4, name.GetProperty("y").GetInt32());
        Assert.Equal(2322, name.GetProperty("width").GetInt32());
        Assert.Equal(112, name.GetProperty("height").GetInt32());
        Assert.Equal("Simplified Arabic", name.GetProperty("fontFace").GetString());
        Assert.Equal(-14, name.GetProperty("fontHeight").GetInt32());
        Assert.Equal(1, name.GetProperty("alignment").GetInt32());

        var number = objects.Single(o => o.GetProperty("expression").GetString() == "cumulativeSum(  1  for group 1 )");
        Assert.Equal(2350, number.GetProperty("x").GetInt32());
        Assert.Equal(329, number.GetProperty("width").GetInt32());
        Assert.Equal("Arial", number.GetProperty("fontFace").GetString());
        Assert.Equal(-12, number.GetProperty("fontHeight").GetInt32());

        // The recovered design width is the end of the two header.1 rules.
        var rule = objects.Where(o => o.GetProperty("type").GetString() == "line")
            .Select(o => o.GetProperty("line").GetProperty("x2").GetInt32())
            .Max();
        Assert.Equal(LegacyMainListLayout.DesignWidthUnits, rule);
        Assert.Equal(2679, rule);
    }

    [Fact]
    public void Main_list_is_true_A4_landscape_with_the_recovered_band_heights()
    {
        Assert.Equal(297, LegacyMainListLayout.Page.WidthMm);
        Assert.Equal(210, LegacyMainListLayout.Page.HeightMm);
        Assert.Equal(5.08, LegacyMainListLayout.Page.MarginLeftMm, 2);
        Assert.Equal(2.79, LegacyMainListLayout.Page.MarginRightMm, 2);
        Assert.Equal(2.44, LegacyMainListLayout.Page.MarginTopMm, 2);
        Assert.Equal(2.44, LegacyMainListLayout.Page.MarginBottomMm, 2);
        Assert.Equal(289.13, LegacyMainListLayout.Page.ContentWidthMm, 3);
        Assert.Equal(205.12, LegacyMainListLayout.Page.ContentHeightMm, 2);
        Assert.Equal(0.1079245987, LegacyMainListLayout.MmPerUnit, 10);

        // 212 / 380 / 124 / 88 units become 22.88 / 41.011 / 13.383 / 9.497 mm.
        Assert.Equal(22.88, LegacyMainListLayout.Mm(212), 3);
        Assert.Equal(41.011, LegacyMainListLayout.Mm(380), 3);
        Assert.Equal(13.383, LegacyMainListLayout.Mm(124), 3);
        Assert.Equal(9.497, LegacyMainListLayout.Mm(88), 3);

        Assert.Equal(9, LegacyMainListLayout.FirstPageCapacity);
        Assert.Equal(12, LegacyMainListLayout.ContinuationPageCapacity);
    }

    [Fact]
    public void Main_list_places_every_recovered_object_at_its_physical_coordinate()
    {
        var family = TestFamily("أ", "ع-1", 7, new[] { TestName("أحمد علي") });
        var block = LegacyMainListLayout.Build(new[] { family }, new DateOnly(2026, 12, 3));
        var page = Assert.Single(block.Pages);

        var title = page.Items.Single(i => i.Text == "التقرير الرئيسي");
        Assert.Equal(121.531, title.LeftMm, 3);
        Assert.Equal(13.664, title.TopMm, 3);
        Assert.Equal(151.958, title.WidthMm, 3);
        Assert.Equal(10.361, title.HeightMm, 3);
        Assert.Equal("Arial (Arabic)", title.FontFamily);
        Assert.Equal(16, title.FontSizePt);
        Assert.True(title.Bold);
        Assert.Equal(FixedTextAlign.Center, title.Align);
        Assert.Equal(FixedTextRole.PageHeader, title.Role);

        var printedOn = page.Items.Single(i => i.Text == "2026/12/03");
        Assert.Equal(6.051, printedOn.LeftMm, 3);
        Assert.Equal(14.528, printedOn.TopMm, 3);
        Assert.Equal(FixedTextDirection.LeftToRight, printedOn.Direction);

        var printDateLabel = page.Items.Single(i => i.Text == " :تاريخ  طباعة الكشف ");
        Assert.Equal(50.516, printDateLabel.LeftMm, 3);
        Assert.Equal(FixedTextDirection.RightToLeft, printDateLabel.Direction);

        var familyLabel = page.Items.Single(i => i.Text == "العائلة");
        Assert.Equal(93.902, familyLabel.LeftMm, 3);
        Assert.Equal(26.615, familyLabel.TopMm, 3);
        Assert.Equal(31.622, familyLabel.WidthMm, 3);
        Assert.True(familyLabel.Boxed);

        // Only the six row-1 cells carry border="2"; the introduction rows do not.
        Assert.Equal(6, page.Items.Count(i => i.Boxed));
        Assert.False(page.Items.Single(i => i.Text == "مصدر").Boxed);
        Assert.False(page.Items.Single(i => i.Role == FixedTextRole.DetailName).Boxed);

        var serial = page.Items.Single(i => i.Text == "7");
        Assert.Equal(229.024, serial.LeftMm, 3);
        Assert.Equal(26.615, serial.TopMm, 3);
        Assert.Equal(32.593, serial.WidthMm, 3);

        var detail = page.Items.Single(i => i.Role == FixedTextRole.DetailName);
        Assert.Equal(6.051, detail.LeftMm, 3);
        Assert.Equal(66.763, detail.TopMm, 3);
        Assert.Equal(250.601, detail.WidthMm, 3);
        Assert.Equal(12.088, detail.HeightMm, 3);
        Assert.Equal("السيد/ أحمد علي     المحترم", detail.Text);
        Assert.Equal("Simplified Arabic", detail.FontFamily);
        Assert.Equal(14, detail.FontSizePt);
        Assert.Equal(FixedTextAlign.Right, detail.Align);
        Assert.Equal(FixedTextDirection.Auto, detail.Direction);

        var number = page.Items.Single(i => i.Role == FixedTextRole.DetailNumber);
        Assert.Equal(258.703, number.LeftMm, 3);
        Assert.Equal("1", number.Text);
        Assert.Equal("Arial", number.FontFamily);
        Assert.Equal(12, number.FontSizePt);

        var footer = page.Items.Single(i => i.Role == FixedTextRole.PageFooter);
        Assert.Equal(6.591, footer.LeftMm, 3);
        Assert.Equal(198.494, footer.TopMm, 3);
        Assert.Equal(61.193, footer.WidthMm, 3);
        Assert.Equal("صفحة 1", footer.Text);
        Assert.Equal("Arial (Arabic)", footer.FontFamily);
        Assert.Equal(10, footer.FontSizePt);

        // The two recovered header.1 rules: x=0..2679 at y=0 and y=376, pen width 5.
        Assert.Equal(2, page.RuleList.Count);
        var topRule = page.RuleList[0];
        Assert.Equal(5.08, topRule.LeftMm, 3);
        Assert.Equal(25.050, topRule.TopMm, 3);
        Assert.Equal(289.13, topRule.WidthMm, 3);
        Assert.Equal(0.540, topRule.ThicknessMm, 3);
        Assert.Equal("#000000", topRule.Color);

        var bottomRule = page.RuleList[1];
        Assert.Equal(25.050, topRule.TopMm, 3);
        Assert.Equal(65.630, bottomRule.TopMm, 3);
    }

    [Fact]
    public void Main_list_first_page_holds_nine_rows_and_continuations_hold_twelve()
    {
        var ten = BuildBlock(10);
        Assert.Equal(2, ten.Pages.Count);
        Assert.Equal(new[] { 9, 1 }, ten.Pages.Select(p => DetailNames(p).Count));

        var twentyOne = BuildBlock(21);
        Assert.Equal(2, twentyOne.Pages.Count);
        Assert.Equal(new[] { 9, 12 }, twentyOne.Pages.Select(p => DetailNames(p).Count));

        var twentyTwo = BuildBlock(22);
        Assert.Equal(3, twentyTwo.Pages.Count);
        Assert.Equal(new[] { 9, 12, 1 }, twentyTwo.Pages.Select(p => DetailNames(p).Count));

        var thirty = BuildBlock(30);
        Assert.Equal(3, thirty.Pages.Count);
        Assert.Equal(new[] { 9, 12, 9 }, thirty.Pages.Select(p => DetailNames(p).Count));
        Assert.Equal(30, thirty.RecordCount);
        Assert.Equal(2, thirty.Pages[0].RuleList.Count);
        Assert.All(thirty.Pages.Skip(1), p => Assert.Empty(p.RuleList));
    }

    [Fact]
    public void Main_list_starts_every_family_on_a_new_page_and_repeats_only_the_page_header()
    {
        var a = TestFamily("أ", "ع1", 1, new[] { TestName("أحمد"), TestName("باسم") });
        var b = TestFamily("أ", "ع2", 2,
            Enumerable.Range(1, 30).Select(i => TestName($"اسم {i:D2}")).ToList());
        var c = TestFamily("ب", "ع3", 3, new[] { TestName("جمال") });

        var block = LegacyMainListLayout.Build(new[] { a, b, c }, new DateOnly(2026, 12, 3));

        Assert.Equal(5, block.Pages.Count);
        Assert.Equal(new[] { 2, 9, 12, 9, 1 }, block.Pages.Select(p => DetailNames(p).Count));
        Assert.Equal(33, block.RecordCount);

        // A page header prints on every page; a group header prints once per family.
        Assert.Equal(5, block.Pages.SelectMany(p => p.Items)
            .Count(i => i.Role == FixedTextRole.PageHeader && i.Text == "التقرير الرئيسي"));
        Assert.Equal(3, block.Pages.SelectMany(p => p.Items)
            .Count(i => i.Role == FixedTextRole.GroupHeader && i.Text == "العائلة"));

        // The group header for the 30-name family is only on the first of its three pages.
        Assert.Contains(block.Pages[1].Items, i => i.Text == "العائلة");
        Assert.DoesNotContain(block.Pages[2].Items, i => i.Text == "العائلة");
        Assert.DoesNotContain(block.Pages[3].Items, i => i.Text == "العائلة");

        Assert.Equal(
            new[] { "صفحة 1", "صفحة 2", "صفحة 3", "صفحة 4", "صفحة 5" },
            block.Pages.SelectMany(p => p.Items)
                .Where(i => i.Role == FixedTextRole.PageFooter)
                .Select(i => i.Text));
    }

    [Fact]
    public void Main_list_prints_every_record_once_beyond_five_thousand()
    {
        const int count = 5001;
        var block = LegacyMainListLayout.Build(
            new[] { FamilyWith(count) },
            new DateOnly(2026, 12, 3));

        Assert.Equal(count, block.RecordCount);
        Assert.Equal(count, DetailNames(block).Count);

        // 9 rows on the first page + 12 on each continuation page = 417 pages for 5001 names.
        Assert.Equal(417, block.Pages.Count);
        Assert.Equal(9, DetailNames(block.Pages[0]).Count);
        Assert.All(block.Pages.Skip(1), p => Assert.InRange(DetailNames(p).Count, 1, 12));

        var numbers = block.Pages.SelectMany(p => p.Items)
            .Where(i => i.Role == FixedTextRole.DetailNumber)
            .Select(i => int.Parse(i.Text, CultureInfo.InvariantCulture))
            .ToList();
        Assert.Equal(count, numbers.Count);
        Assert.Equal(Enumerable.Range(1, count), numbers);
        Assert.Equal(count, numbers.Distinct().Count());
        Assert.Equal(count, DetailNames(block).Select(i => i.Text).Distinct().Count());
    }

    [Fact]
    public async Task Store_reads_more_than_five_thousand_selected_rows_without_truncation()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "ع1", 1);
        await SeedSelectedNamesAsync(test, family.Id, 5001);

        var all = await test.Store.GetAllSelectedAsync(pageSize: 512);
        Assert.Equal(5001, all.Count);
        Assert.Equal(1, all[0].Family.Serial);

        var reports = new ReportService(test.Store, test.Clock);
        var model = await reports.BuildAsync(new ReportRequest(ReportType.MainList));
        var block = MainListBlock(model);

        Assert.Equal(5001, block.RecordCount);
        Assert.Equal(5001, DetailNames(block).Count);
        Assert.Equal(417, block.Pages.Count);
    }

    [Fact]
    public async Task Main_list_uses_the_legacy_order_serial_then_category_then_family_then_name()
    {
        await using var test = await TestStore.CreateAsync();
        var categoryB = await test.CreateCategoryAsync("ب", "ب");
        var categoryA = await test.CreateCategoryAsync("أ", "أ");

        var a1 = await test.CreateFamilyAsync(categoryA.Id, "ع1", 1);
        var b1 = await test.CreateFamilyAsync(categoryB.Id, "ع1", 1);
        var a2 = await test.CreateFamilyAsync(categoryA.Id, "ع2", 2);

        var ahmad = await test.CreateNameAsync(a1.Id, "أحمد علي", "أحمد", "علي");
        var basim = await test.CreateNameAsync(a1.Id, "باسم علي", "باسم", "علي");
        var jamal = await test.CreateNameAsync(b1.Id, "جمال علي", "جمال", "علي");
        var dawood = await test.CreateNameAsync(a2.Id, "داوود علي", "داوود", "علي");

        await test.Selection.SelectFamilyAsync(a1.Id, true);
        await test.Selection.SelectFamilyAsync(b1.Id, true);
        await test.Selection.SelectFamilyAsync(a2.Id, true);

        var reports = new ReportService(test.Store, test.Clock);
        var block = MainListBlock(await reports.BuildAsync(new ReportRequest(ReportType.MainList)));

        Assert.Equal(
            new[]
            {
                NameFormatting.ComposePrintLine(ahmad),
                NameFormatting.ComposePrintLine(basim),
                NameFormatting.ComposePrintLine(jamal),
                NameFormatting.ComposePrintLine(dawood)
            },
            DetailNames(block).Select(i => i.Text));
    }

    [Fact]
    public async Task Main_list_prints_only_marked_names_and_never_revives_archived_ones()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var family = await test.CreateFamilyAsync(category.Id, "ع1", 1);
        var selected = await test.CreateNameAsync(family.Id, "أحمد علي", "أحمد", "علي");
        var unselected = await test.CreateNameAsync(family.Id, "سعيد علي", "سعيد", "علي");

        await test.Store.SetNameSelectedAsync(selected.Id, true);
        await test.Store.SetNameSelectedAsync(unselected.Id, false);

        var reports = new ReportService(test.Store, test.Clock);
        var block = MainListBlock(await reports.BuildAsync(new ReportRequest(ReportType.MainList)));

        Assert.Equal(1, block.RecordCount);
        var text = Assert.Single(DetailNames(block)).Text;
        Assert.Contains("أحمد علي", text);
        Assert.DoesNotContain("سعيد علي", text);

        // A selected archived row is not part of the live list.
        await test.Store.SetNameSelectedAsync(unselected.Id, true);
        await test.Store.SetNameArchivedAsync(unselected.Id, true);
        block = MainListBlock(await reports.BuildAsync(new ReportRequest(ReportType.MainList)));

        Assert.Equal(1, block.RecordCount);
        Assert.DoesNotContain(DetailNames(block), i => i.Text.Contains("سعيد علي", StringComparison.Ordinal));
    }

    [Fact]
    public void Main_list_uses_the_recovered_print_fonts_and_an_explicit_legacy_alias()
    {
        var block = BuildBlock(1);
        var items = block.Pages[0].Items;

        Assert.Equal("Arial (Arabic)", items.Single(i => i.Text == "التقرير الرئيسي").FontFamily);
        Assert.Equal("Simplified Arabic", items.Single(i => i.Text == "العائلة").FontFamily);
        Assert.Equal("Simplified Arabic", items.Single(i => i.Role == FixedTextRole.DetailName).FontFamily);
        Assert.Equal("Arial", items.Single(i => i.Role == FixedTextRole.DetailNumber).FontFamily);
        Assert.Equal("Arial (Arabic)", items.Single(i => i.Role == FixedTextRole.PageFooter).FontFamily);
        Assert.Equal("Simplified Arabic", items.Single(i => i.Text == ":تاريخ الادخال").FontFamily);

        Assert.Equal("Arial", LegacyMainListLayout.ResolveFont("Arial (Arabic)"));
        Assert.Equal("Simplified Arabic", LegacyMainListLayout.ResolveFont("Simplified Arabic"));
        Assert.Equal("Arial", LegacyMainListLayout.ResolveFont("Arial"));
        Assert.DoesNotContain("Segoe UI", string.Join("|", LegacyMainListLayout.FontSubstitutions.Values));
    }

    [Fact]
    public void Main_list_keeps_Arabic_English_and_mixed_names_in_logical_order()
    {
        var arabic = TestName("أحمد علي");
        var english = TestName("John Smith", prefix: "Mr. ", suffix: "Jr.");
        var mixed = TestName("John Smith", prefix: "السيد/ ", suffix: "المحترم");
        var block = LegacyMainListLayout.Build(
            new[] { TestFamily("أ", "ع1", 1, new[] { arabic, english, mixed }) },
            new DateOnly(2026, 12, 3));

        var texts = DetailNames(block).Select(i => i.Text).ToList();
        Assert.Equal("السيد/ أحمد علي     المحترم", texts[0]);
        Assert.Equal("Mr. John Smith     Jr.", texts[1]);
        Assert.Equal("السيد/ John Smith     المحترم", texts[2]);
        Assert.All(DetailNames(block), i => Assert.Equal(FixedTextDirection.Auto, i.Direction));
        Assert.All(DetailNames(block), i => Assert.Equal(FixedTextAlign.Right, i.Align));

        var html = new HtmlDocumentRenderer().Render(
            new DocumentModel("التقرير الرئيسي", PageSetup.LegacyMainList,
                new[] { new DocumentSection(new DocumentBlock[] { block }) }));

        Assert.Contains("Mr. John Smith     Jr.", html);
        Assert.Contains("السيد/ John Smith     المحترم", html);
        Assert.DoesNotContain('\u202A', html);
        Assert.DoesNotContain('\u202B', html);
        Assert.DoesNotContain('\u202D', html);
        Assert.DoesNotContain('\u202E', html);
        Assert.DoesNotContain('\u2066', html);
        Assert.DoesNotContain('\u2067', html);
        Assert.DoesNotContain('\u2069', html);
    }

    [Fact]
    public void Main_list_never_places_text_outside_the_A4_sheet_or_under_the_footer()
    {
        var block = BuildBlock(30);
        Assert.All(block.Pages, page =>
        {
            Assert.All(page.Items, item =>
            {
                Assert.InRange(item.LeftMm, 0, 297);
                Assert.InRange(item.TopMm, 0, 210);
                Assert.True(item.LeftMm + item.WidthMm <= 297.01,
                    $"{item.LegacyObject} exceeds the right edge");
                Assert.True(item.TopMm + item.HeightMm <= 210.01,
                    $"{item.LegacyObject} exceeds the bottom edge");
            });

            Assert.All(page.RuleList, rule =>
            {
                Assert.True(rule.LeftMm >= 0 && rule.TopMm >= 0);
                Assert.True(rule.LeftMm + rule.WidthMm <= 297.01);
                Assert.True(rule.TopMm + rule.ThicknessMm <= 210.01);
            });
        });

        var footerTop = block.Pages[0].Items.Single(i => i.Role == FixedTextRole.PageFooter).TopMm;
        Assert.All(block.Pages.SelectMany(p => p.Items)
                .Where(i => i.Role is FixedTextRole.DetailName or FixedTextRole.DetailNumber),
            item => Assert.True(item.TopMm + item.HeightMm <= footerTop + 0.001,
                $"{item.LegacyObject} overlaps the footer on page"));
    }

    [Fact]
    public void Main_list_reports_an_overlong_name_instead_of_dropping_the_record()
    {
        var longName = new string('م', 400);
        var block = LegacyMainListLayout.Build(
            new[] { TestFamily("أ", "ع1", 1, new[] { TestName(longName) }) },
            new DateOnly(2026, 12, 3));

        Assert.Equal(1, block.RecordCount);
        Assert.Single(DetailNames(block));
        Assert.NotEmpty(block.WarningList);
        Assert.Contains("name 1", block.WarningList[0]);
        Assert.Contains("clips", block.WarningList[0]);
        Assert.True(LegacyMainListLayout.EstimateTextWidthMm(longName, 14) > 250);
    }

    [Fact]
    public void Html_renderer_emits_fixed_main_list_pages_without_theme_styling()
    {
        var html = new HtmlDocumentRenderer().Render(MainListModel(22));

        Assert.Equal(3, html.Split("class=\"page fixed-page\"").Length - 1);
        Assert.Contains("@page { size: 297mm 210mm; margin: 0; }", html);
        Assert.Contains("white-space: pre;", html);
        Assert.Contains("left:121.531mm;top:13.664mm;width:151.958mm;height:10.361mm", html);
        Assert.Contains("left:6.051mm;top:66.763mm;width:250.601mm;height:12.088mm", html);
        Assert.Contains("font-family:'Simplified Arabic', Arial, sans-serif", html);
        Assert.Contains("font-family:'Arial (Arabic)', Arial, sans-serif", html);
        Assert.Contains("font-size:14pt", html);
        Assert.Contains("dir=\"auto\"", html);
        Assert.Contains("السيد/ اسم 00001     المحترم", html);
        Assert.Contains("class=\"page fixed-page\" style=\"width:297mm;height:210mm;\"", html);
        Assert.Equal(2, html.Split("class=\"fixed-rule\"").Length - 1);
        Assert.Contains("left:5.08mm;top:25.05mm;width:289.13mm;height:0.54mm;background:#000000;", html);
        Assert.Equal(6, html.Split("border:0.2mm solid #000000;").Length - 1);
        Assert.DoesNotContain("Segoe UI", html[html.IndexOf("class=\"page fixed-page\"", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void Docx_renderer_uses_page_anchored_frames_and_keeps_every_name()
    {
        var path = Path.Combine(Path.GetTempPath(), "dawati-tests", Guid.NewGuid().ToString("N") + ".docx");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            new DocxDocumentRenderer().Render(MainListModel(22), path);

            using var document = WordprocessingDocument.Open(path, false);
            var body = document.MainDocumentPart!.Document!.Body!;
            var frames = body.Descendants<FrameProperties>().ToList();

            Assert.NotEmpty(frames);
            Assert.All(frames, frame =>
            {
                Assert.Equal(HorizontalAnchorValues.Page, frame.HorizontalPosition!.Value);
                Assert.Equal(VerticalAnchorValues.Page, frame.VerticalPosition!.Value);
                Assert.Equal(HeightRuleValues.Exact, frame.HeightType!.Value);
            });

            var texts = body.Descendants<Text>().ToList();
            Assert.Contains(texts, t => t.Text == "السيد/ اسم 00001     المحترم");
            Assert.Contains("اسم 00022", string.Concat(texts.Select(t => t.Text)));
            Assert.Equal(2, body.Descendants<PageBreakBefore>().Count());

            var borders = body.Descendants<ParagraphBorders>().ToList();
            Assert.Equal(8, borders.Count); // two rules + six bordered row-1 cells
            Assert.Equal(6, borders.Count(b => b.Elements<TopBorder>().Any()));
            Assert.All(borders, b =>
            {
                var bottom = b.Elements<BottomBorder>().Single();
                Assert.Equal(BorderValues.Single, bottom.Val!.Value);
            });
            Assert.All(borders.Where(b => b.Elements<TopBorder>().Any()), b =>
            {
                Assert.Single(b.Elements<LeftBorder>());
                Assert.Single(b.Elements<RightBorder>());
                Assert.Equal((uint)4, b.Elements<TopBorder>().Single().Size!.Value);
            });
            Assert.All(borders.Where(b => !b.Elements<TopBorder>().Any()), b =>
                Assert.Equal((uint)12, b.Elements<BottomBorder>().Single().Size!.Value));

            var pageSize = body.Descendants<PageSize>().Single();
            Assert.Equal(16838u, pageSize.Width!.Value);
            Assert.Equal(11906u, pageSize.Height!.Value);
            Assert.Equal(PageOrientationValues.Landscape, pageSize.Orient!.Value);

            var xml = document.MainDocumentPart.Document.OuterXml;
            Assert.Contains("w:cs=\"Simplified Arabic\"", xml);
            Assert.Contains("w:cs=\"Arial\"", xml);
            Assert.Contains("w:sz w:val=\"28\"", xml);
            Assert.Contains("w:rtl", xml);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task Main_list_pdf_is_true_A4_landscape_and_contains_every_page()
    {
        var exporter = new EdgePdfExporter();
        var path = Path.Combine(Path.GetTempPath(), "dawati-tests",
            Guid.NewGuid().ToString("N") + ".pdf");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        try
        {
            await exporter.ExportAsync(
                new HtmlDocumentRenderer().Render(MainListModel(22)),
                path);
            var bytes = await File.ReadAllBytesAsync(path);

            // 297 x 210 mm = 841.89 x 595.28 pt. Three fixed pages in, three pages out.
            Assert.True(PdfTextLayer.HasMediaBox(bytes, 841.89, 595.28),
                "the main-list PDF is not A4 landscape");
            Assert.Equal(3, PdfTextLayer.PageCount(bytes));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static async Task SeedSelectedNamesAsync(TestStore test, string familyId, int count)
    {
        await using var connection = test.Store.CreateConnection();
        await using var transaction = (Microsoft.Data.Sqlite.SqliteTransaction)await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO names (id, family_id, full_name, part1, part2, part3, part4, part5,
                               honorific_prefix, honorific_suffix, search_key, is_selected, is_archived,
                               created_at, updated_at, legacy_key)
            VALUES ($id, $family, $full, $p1, NULL, NULL, NULL, NULL,
                    'السيد/ ', 'المحترم', '', 1, 0, $created, $updated, NULL);
            """;

        var id = command.Parameters.Add("$id", Microsoft.Data.Sqlite.SqliteType.Text);
        var family = command.Parameters.Add("$family", Microsoft.Data.Sqlite.SqliteType.Text);
        var full = command.Parameters.Add("$full", Microsoft.Data.Sqlite.SqliteType.Text);
        var p1 = command.Parameters.Add("$p1", Microsoft.Data.Sqlite.SqliteType.Text);
        var created = command.Parameters.Add("$created", Microsoft.Data.Sqlite.SqliteType.Text);
        var updated = command.Parameters.Add("$updated", Microsoft.Data.Sqlite.SqliteType.Text);
        family.Value = familyId;
        var timestamp = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        created.Value = timestamp;
        updated.Value = timestamp;
        command.Prepare();

        for (var i = 1; i <= count; i++)
        {
            id.Value = $"bulk-{i:D5}";
            full.Value = $"اسم {i:D5}";
            p1.Value = full.Value;
            await command.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
    }

    [Fact]
    public async Task Pdf_text_layer_maps_glyphs_to_Arabic_presentation_forms_known_limitation()
    {
        // MEASURED BEHAVIOUR, not a requirement.
        //
        // Edge/Chromium shapes Arabic with HarfBuzz and then writes a /ToUnicode CMap that maps
        // each shaped glyph back to an Arabic presentation form (U+FB50..U+FEFE), e.g. U+FE8E
        // "ARABIC LETTER ALEF FINAL FORM", instead of U+0627. The page looks correct and the text
        // is selectable, but copying or searching it yields presentation forms, so a search for
        // a stored name does not match the PDF text.
        //
        // This test pins that behaviour so an improvement (a renderer that emits logical
        // characters) is detected instead of silently passing. See
        // docs/PDF-ENGINE-DECISION.md §"Measured limitation" and docs/KNOWN-LIMITATIONS.md.
        var exporter = new EdgePdfExporter();
        var path = Path.Combine(Path.GetTempPath(), "dawati-tests",
            Guid.NewGuid().ToString("N") + ".pdf");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        try
        {
            await exporter.ExportAsync(new HtmlDocumentRenderer().Render(SampleDocument()), path);
            var codePoints = PdfTextLayer.MappedCodePoints(await File.ReadAllBytesAsync(path));

            var arabic = codePoints.Where(c => c is >= 0x0600 and <= 0x06FF).ToList();
            var presentation = codePoints.Where(c => c is >= 0xFB50 and <= 0xFEFE).ToList();

            Assert.NotEmpty(arabic);
            Assert.NotEmpty(presentation);

            // No bidi control characters are baked into the document.
            Assert.DoesNotContain(codePoints, c => c is >= 0x202A and <= 0x202E or >= 0x2066 and <= 0x2069);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
