using System.Globalization;
using System.Text;
using DawatiHub.Application;
using DawatiHub.Domain;
using DawatiHub.Documents;
using DawatiHub.Infrastructure;

namespace DawatiHub.Migration;

/// <summary>
/// Local, non-shipping migration tool. It only ever reads the <c>dbunload</c> extracts
/// produced from a disposable copy of the legacy database, and writes to a new DawatiHub
/// SQLite file. It never opens, attaches or writes the original database.
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

        if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
        {
            PrintUsage();
            return args.Length == 0 ? 1 : 0;
        }

        var command = args[0].ToLowerInvariant();
        var options = ParseOptions(args.Skip(1).ToArray());

        try
        {
            return command switch
            {
                "import" => await ImportAsync(options),
                "stats" => await StatsAsync(options),
                "verify" => await VerifyAsync(options),
                "reconcile" => await ReconcileAsync(options),
                "export" => await ExportAsync(options),
                _ => Unknown(command)
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ERROR {ex.GetType().Name}: {ex.Message}");
            return 2;
        }
    }

    private static int Unknown(string command)
    {
        Console.Error.WriteLine($"Unknown command '{command}'.");
        PrintUsage();
        return 1;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("""
            DawatiHub.Migration — legacy extract importer (never touches the original database)

            Usage:
              DawatiHub.Migration import --catg <catg.csv> --subcatg <subcatg.csv> --name <name.csv>
                                        --database <dawati.db> [--source <label>] [--encoding windows-1256]
              DawatiHub.Migration stats  --database <dawati.db>
              DawatiHub.Migration verify --database <dawati.db>
              DawatiHub.Migration reconcile --catg <catg.csv> --subcatg <subcatg.csv> --name <name.csv>
                                            --database <dawati.db>
              DawatiHub.Migration export --database <dawati.db> --report mainlist|index|labels|envelope|missing
                                         --format pdf|docx|html --out <file> [--preset laser-5267] [--design laser-5267|label-1x7|label-2|label-2-new] [--category <id>]

            The input files are the dbunload ASCII extracts produced from a disposable copy of
            the legacy database. Every source row is staged verbatim before promotion, and
            re-running an import is idempotent.
            """);
    }

    private static async Task<int> ImportAsync(IReadOnlyDictionary<string, string> options)
    {
        foreach (var required in new[] { "catg", "subcatg", "name", "database" })
        {
            if (!options.TryGetValue(required, out var path) || string.IsNullOrWhiteSpace(path))
            {
                Console.Error.WriteLine($"Missing required option --{required}.");
                return 1;
            }

            if (required != "database" && !File.Exists(path))
            {
                Console.Error.WriteLine($"Input not found: {path}");
                return 1;
            }
        }

        var database = Path.GetFullPath(options["database"]);
        if (database.Contains(Path.DirectorySeparatorChar + "marriage-", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Refusing to write inside a legacy source folder. Choose a new database path.");
            return 1;
        }

        var store = new SqliteDataStore(database);
        await store.InitializeAsync();

        var source = options.TryGetValue("source", out var label) && !string.IsNullOrWhiteSpace(label)
            ? label
            : "legacy-unload";
        var encoding = options.TryGetValue("encoding", out var enc) && !string.IsNullOrWhiteSpace(enc)
            ? enc
            : "auto";

        var importer = new LegacyCsvImporter(store);
        var report = await importer.ImportAsync(new LegacyImportOptions(
            options["catg"],
            options["subcatg"],
            options["name"],
            source,
            encoding));

        Console.WriteLine("IMPORT COMPLETE");
        Console.WriteLine($"  batch              {report.BatchId}");
        Console.WriteLine($"  source rows        categories={report.SourceCategories} families={report.SourceFamilies} names={report.SourceNames}");
        Console.WriteLine($"  inserted           categories={report.InsertedCategories} families={report.InsertedFamilies} names={report.InsertedNames}");
        Console.WriteLine($"  skipped (already)  families={report.SkippedFamilies} names={report.SkippedNames}");
        Console.WriteLine($"  orphans            families={report.OrphanFamilies} names={report.OrphanNames}");

        foreach (var warning in report.Warnings)
        {
            Console.WriteLine($"  warning            {warning}");
        }

        var stats = await store.GetStatisticsAsync();
        Console.WriteLine($"  store totals       categories={stats.Categories} families={stats.Families} names={stats.Names} selected={stats.SelectedNames}");

        var integrity = await store.CheckIntegrityAsync();
        Console.WriteLine($"  integrity          {(integrity.Ok ? "OK" : "FAILED")} ({integrity.Details})");
        return integrity.Ok ? 0 : 3;
    }

    private static async Task<int> StatsAsync(IReadOnlyDictionary<string, string> options)
    {
        if (!TryOpen(options, out var store))
        {
            return 1;
        }

        var stats = await store!.GetStatisticsAsync();
        Console.WriteLine($"database   {store.DatabasePath}");
        Console.WriteLine($"categories {stats.Categories} (archived families {stats.ArchivedFamilies})");
        Console.WriteLine($"families   {stats.Families}");
        Console.WriteLine($"names      {stats.Names}");
        Console.WriteLine($"selected   {stats.SelectedNames}");
        Console.WriteLine($"archived   names={stats.ArchivedNames}");

        var categories = await store.GetCategoriesAsync(includeArchived: true);
        foreach (var category in categories)
        {
            var families = await store.GetFamiliesAsync(category.Id, includeArchived: true);
            var diagnostics = NumberingDiagnosticsAnalyzer.Analyze(
                category.Id,
                families.Select(f => f.Family));
            Console.WriteLine(
                $"category   {category.Code}: families={diagnostics.FamilyCount} " +
                $"serials={ArabicText.FormatSerial(diagnostics.MinSerial)}..{ArabicText.FormatSerial(diagnostics.MaxSerial)} " +
                $"missing={diagnostics.MissingNumbers.Count} duplicates={diagnostics.DuplicateSerials.Count} " +
                $"trailing={diagnostics.TrailingGapCount} archived={families.Count(f => f.Family.IsArchived)}");
        }

        return 0;
    }

    private static async Task<int> VerifyAsync(IReadOnlyDictionary<string, string> options)
    {
        if (!TryOpen(options, out var store))
        {
            return 1;
        }

        var integrity = await store!.CheckIntegrityAsync();
        Console.WriteLine($"database  {store.DatabasePath}");
        Console.WriteLine($"integrity {(integrity.Ok ? "OK" : "FAILED")} ({integrity.Details})");
        return integrity.Ok ? 0 : 3;
    }

    /// <summary>
    /// Renders a report from the imported store to PDF, DOCX or HTML. This is the same
    /// pipeline the desktop uses, so an exported file is reproducible without the UI.
    /// </summary>
    private static async Task<int> ExportAsync(IReadOnlyDictionary<string, string> options)
    {
        if (!TryOpen(options, out var store))
        {
            return 1;
        }

        if (!options.TryGetValue("report", out var reportName))
        {
            Console.Error.WriteLine("Use --report mainlist|index|labels|envelope|missing.");
            return 1;
        }

        var normalizedReport = reportName.Replace("-", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
        var reportType = normalizedReport switch
        {
            "mainlist" => ReportType.MainList,
            "index" => ReportType.Index,
            "labels" => ReportType.Labels,
            "envelope" => ReportType.Envelope,
            "missing" or "missingnumbers" => ReportType.MissingNumbers,
            _ => (ReportType?)null
        };

        if (reportType is null)
        {
            Console.Error.WriteLine("Use --report mainlist|index|labels|envelope|missing.");
            return 1;
        }

        var format = options.TryGetValue("format", out var requestedFormat)
            ? requestedFormat.ToLowerInvariant()
            : "pdf";
        if (format is not ("pdf" or "docx" or "html"))
        {
            Console.Error.WriteLine("Use --format pdf|docx|html.");
            return 1;
        }

        var output = options.TryGetValue("out", out var requestedPath) && !string.IsNullOrWhiteSpace(requestedPath)
            ? requestedPath
            : Path.Combine(Environment.CurrentDirectory, reportName.ToLowerInvariant() + "." + format);

        var categoryId = options.TryGetValue("category", out var category) ? category : null;
        var preset = options.TryGetValue("preset", out var labelPreset) ? labelPreset : null;
        var design = options.TryGetValue("design", out var labelDesign) ? labelDesign : null;

        var reports = new ReportService(store!);
        var model = await reports.BuildAsync(new ReportRequest(reportType.Value, categoryId, preset, design));
        var documents = new DocumentExportService(
            new HtmlDocumentRenderer(),
            new DocxDocumentRenderer(),
            new EdgePdfExporter());

        var directory = Path.GetDirectoryName(Path.GetFullPath(output));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        switch (format)
        {
            case "pdf":
                await documents.ExportPdfAsync(model, output);
                break;
            case "docx":
                documents.ExportDocx(model, output);
                break;
            default:
                await File.WriteAllTextAsync(output, documents.RenderHtml(model), new UTF8Encoding(false));
                break;
        }

        var info = new FileInfo(output);
        Console.WriteLine("EXPORT");
        Console.WriteLine($"  report   {reportType} ({model.Sections.Count} section(s), {model.Page.WidthMm}x{model.Page.HeightMm} mm)");
        Console.WriteLine($"  file     {info.FullName}");
        Console.WriteLine($"  bytes    {info.Length}");
        return info.Length > 0 ? 0 : 3;
    }

    private static string Field(string[] row, int index) => index < row.Length ? row[index] : string.Empty;

    /// <summary>
    /// Row-by-row comparison of the source extracts against the imported store. It never
    /// prints record values; only counts, field names and source row ordinals.
    /// </summary>
    private static async Task<int> ReconcileAsync(IReadOnlyDictionary<string, string> options)
    {
        foreach (var required in new[] { "catg", "subcatg", "name", "database" })
        {
            if (!options.TryGetValue(required, out var path) || !File.Exists(path))
            {
                Console.Error.WriteLine($"Missing or unreadable --{required}.");
                return 1;
            }
        }

        var store = new SqliteDataStore(options["database"]);
        await store.InitializeAsync();
        var encoding = Encoding.GetEncoding("windows-1256");

        var categoryRows = LegacyCsvImporter.ReadUnloadFile(options["catg"], encoding);
        var familyRows = LegacyCsvImporter.ReadUnloadFile(options["subcatg"], encoding);
        var nameRows = LegacyCsvImporter.ReadUnloadFile(options["name"], encoding);

        var mismatches = 0;
        var checks = 0;
        var missingCategories = 0;

        foreach (var row in categoryRows)
        {
            checks++;
            if (await store.FindCategoryByCodeAsync(Field(row, 0)) is null)
            {
                missingCategories++;
                mismatches++;
            }
        }

        var familyIds = new Dictionary<string, string>(StringComparer.Ordinal);
        var familyMismatches = 0;
        foreach (var row in familyRows)
        {
            checks++;
            var categoryCode = Field(row, 1);
            var familyCode = Field(row, 2);
            var category = await store.FindCategoryByCodeAsync(categoryCode);
            var family = category is null ? null : await store.FindFamilyByCodeAsync(category.Id, familyCode);
            if (family is null)
            {
                familyMismatches++;
                mismatches++;
                continue;
            }

            familyIds[categoryCode + "|" + familyCode] = family.Id;

            var serial = ParseDouble(Field(row, 0));
            var date = LegacyDateParser.Parse(Field(row, 5));
            if (Math.Abs(family.Serial - serial) > 0.0000001 ||
                !string.Equals(family.IntroducedBy, NullIfEmpty(Field(row, 3)), StringComparison.Ordinal) ||
                !string.Equals(family.RecommendedBy, NullIfEmpty(Field(row, 4)), StringComparison.Ordinal) ||
                family.IntroducedOn != date)
            {
                familyMismatches++;
                mismatches++;
            }
        }

        var nameMismatches = 0;
        var fieldMismatchCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        void Flag(string field)
        {
            nameMismatches++;
            fieldMismatchCounts[field] = fieldMismatchCounts.GetValueOrDefault(field) + 1;
        }
        var nameCache = new Dictionary<string, Dictionary<string, DawatiHub.Domain.NameRecord>>(StringComparer.Ordinal);
        for (var index = 0; index < nameRows.Count; index++)
        {
            checks++;
            var row = nameRows[index];
            var key = Field(row, 0) + "|" + Field(row, 1);
            if (!familyIds.TryGetValue(key, out var familyId))
            {
                nameMismatches++;
                mismatches++;
                continue;
            }

            if (!nameCache.TryGetValue(familyId, out var byKey))
            {
                byKey = new Dictionary<string, DawatiHub.Domain.NameRecord>(StringComparer.Ordinal);
                foreach (var existing in await store.GetNamesAsync(familyId, includeArchived: true, limit: int.MaxValue))
                {
                    if (existing.LegacyKey is not null)
                    {
                        byKey[existing.LegacyKey] = existing;
                    }
                }

                nameCache[familyId] = byKey;
            }

            var legacyKey = key + "|" + Field(row, 2);
            if (!byKey.TryGetValue(legacyKey, out var name))
            {
                nameMismatches++;
                mismatches++;
                continue;
            }

            if (!string.Equals(name.FullName, Field(row, 2), StringComparison.Ordinal))
            {
                Flag("full_name");
            }

            if (!string.Equals(name.Part1, NullIfEmpty(Field(row, 3)), StringComparison.Ordinal))
            {
                Flag("name_1");
            }

            if (!string.Equals(name.Part2, NullIfEmpty(Field(row, 4)), StringComparison.Ordinal))
            {
                Flag("name_2");
            }

            if (!string.Equals(name.Part3, NullIfEmpty(Field(row, 5)), StringComparison.Ordinal))
            {
                Flag("name_3");
            }

            if (!string.Equals(name.Part4, NullIfEmpty(Field(row, 6)), StringComparison.Ordinal))
            {
                Flag("name_4");
            }

            if (!string.Equals(name.Part5, NullIfEmpty(Field(row, 7)), StringComparison.Ordinal))
            {
                Flag("name_5");
            }

            if (!string.Equals(name.HonorificPrefix, Field(row, 8), StringComparison.Ordinal))
            {
                Flag("mr");
            }

            if (!string.Equals(name.HonorificSuffix, Field(row, 9), StringComparison.Ordinal))
            {
                Flag("last_word");
            }

            if (name.IsSelected != (Field(row, 10) == "1"))
            {
                Flag("mark");
            }
        }

        var stats = await store.GetStatisticsAsync();
        mismatches += nameMismatches;
        var countMismatches = 0;
        if (stats.Categories != categoryRows.Count)
        {
            countMismatches++;
        }

        if (stats.Families != familyRows.Count)
        {
            countMismatches++;
        }

        if (stats.Names != nameRows.Count)
        {
            countMismatches++;
        }

        Console.WriteLine("RECONCILIATION");
        Console.WriteLine($"  source rows        categories={categoryRows.Count} families={familyRows.Count} names={nameRows.Count}");
        Console.WriteLine($"  store rows         categories={stats.Categories} families={stats.Families} names={stats.Names}");
        Console.WriteLine($"  field checks       {checks}");
        Console.WriteLine($"  missing category   {missingCategories}");
        Console.WriteLine($"  family mismatches  {familyMismatches}");
        Console.WriteLine($"  name mismatches    {nameMismatches}");
        foreach (var (field, count) in fieldMismatchCounts.OrderByDescending(k => k.Value))
        {
            Console.WriteLine($"    field {field,-10} {count}");
        }

        Console.WriteLine($"  count mismatches   {countMismatches}");
        Console.WriteLine($"  family mark        staged in legacy_rows only (not a Dawati field)");
        Console.WriteLine($"  result             {(mismatches == 0 && countMismatches == 0 ? "PASS" : "FAIL")}");
        return mismatches == 0 && countMismatches == 0 ? 0 : 3;
    }

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    private static double ParseDouble(string value)
        => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;

    private static bool TryOpen(IReadOnlyDictionary<string, string> options, out SqliteDataStore? store)
    {
        store = null;
        if (!options.TryGetValue("database", out var path) || !File.Exists(path))
        {
            Console.Error.WriteLine("Missing or unreadable --database.");
            return false;
        }

        store = new SqliteDataStore(path);
        return true;
    }

    private static Dictionary<string, string> ParseOptions(string[] args)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var name = arg[2..];
            if (name.Contains('=', StringComparison.Ordinal))
            {
                var split = name.Split('=', 2);
                options[split[0]] = split[1];
                continue;
            }

            if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                options[name] = args[i + 1];
                i++;
            }
            else
            {
                options[name] = "true";
            }
        }

        return options;
    }
}
