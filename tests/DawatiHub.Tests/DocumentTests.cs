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
        Assert.Contains("padding:5.08mm 2.79mm 2.44mm 2.44mm", html);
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
}
