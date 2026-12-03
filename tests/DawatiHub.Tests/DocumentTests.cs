using System.Text;
using DawatiHub.Application;
using DawatiHub.Documents;
using DawatiHub.Domain;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace DawatiHub.Tests;

public sealed class DocumentTests
{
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
    public async Task Main_list_report_contains_one_page_per_selected_family()
    {
        await using var test = await TestStore.CreateAsync();
        var category = await test.CreateCategoryAsync();
        var first = await test.CreateFamilyAsync(category.Id, "الأولى", 1);
        var second = await test.CreateFamilyAsync(category.Id, "الثانية", 2);
        await test.CreateNameAsync(first.Id, "أحمد علي", "أحمد", "علي");
        await test.CreateNameAsync(second.Id, "سعيد علي", "سعيد", "علي");

        await test.Selection.SelectFamilyAsync(first.Id, true);
        await test.Selection.SelectFamilyAsync(second.Id, true);

        var reports = new ReportService(test.Store);
        var model = await reports.BuildAsync(new ReportRequest(ReportType.MainList));

        Assert.Equal(2, model.Sections.Count);
        Assert.Equal(297, model.Page.WidthMm);
        Assert.Equal(210, model.Page.HeightMm);
        Assert.All(model.Sections, section => Assert.Contains(section.Blocks, b => b is TableBlock));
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
