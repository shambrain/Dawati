using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DawatiHub.Domain;

namespace DawatiHub.Infrastructure;

public sealed record LegacyImportOptions(
    string CategoryDataFile,
    string FamilyDataFile,
    string NameDataFile,
    string SourceName,
    string EncodingName = "auto");

public sealed record LegacyImportReport(
    string BatchId,
    int SourceCategories,
    int SourceFamilies,
    int SourceNames,
    int InsertedCategories,
    int InsertedFamilies,
    int InsertedNames,
    int SkippedFamilies,
    int SkippedNames,
    int OrphanFamilies,
    int OrphanNames,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Reads the <c>dbunload</c> ASCII extracts produced from a disposable copy of the
/// legacy database. Every source row is first written verbatim to <c>legacy_rows</c>
/// (raw values, row ordinal, row hash, batch hash) before anything is promoted, so
/// duplicates and exact spacing survive even when the modern model rejects them.
/// </summary>
public sealed class LegacyCsvImporter(SqliteDataStore store)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<LegacyImportReport> ImportAsync(LegacyImportOptions options, CancellationToken cancellationToken = default)
    {
        var encodingName = string.Equals(options.EncodingName, "auto", StringComparison.OrdinalIgnoreCase)
            ? "windows-1256"
            : options.EncodingName;
        var encoding = Encoding.GetEncoding(encodingName);
        var categories = ReadUnloadFile(options.CategoryDataFile, encoding);
        var families = ReadUnloadFile(options.FamilyDataFile, encoding);
        var names = ReadUnloadFile(options.NameDataFile, encoding);

        var combinedHash = HashFiles(options.CategoryDataFile, options.FamilyDataFile, options.NameDataFile);
        var batchId = await store.CreateLegacyBatchAsync(options.SourceName, combinedHash, options.EncodingName, cancellationToken);

        foreach (var (row, index) in categories.Select((r, i) => (r, i)))
        {
            await StageAsync(batchId, "catg", index + 1, row, cancellationToken);
        }

        foreach (var (row, index) in families.Select((r, i) => (r, i)))
        {
            await StageAsync(batchId, "subcatg", index + 1, row, cancellationToken);
        }

        foreach (var (row, index) in names.Select((r, i) => (r, i)))
        {
            await StageAsync(batchId, "name", index + 1, row, cancellationToken);
        }

        var warnings = new List<string>();
        var categoryMap = new Dictionary<string, string>(StringComparer.Ordinal);
        var insertedCategories = 0;

        foreach (var row in categories)
        {
            var code = Field(row, 0);
            if (code.Length == 0)
            {
                warnings.Add("catg: blank category code skipped.");
                continue;
            }

            var existing = await store.FindCategoryByCodeAsync(code, cancellationToken);
            if (existing is null)
            {
                var category = new Category
                {
                    Code = code,
                    Name = code,
                    SearchKey = ArabicText.NormalizeForSearch(code),
                    IsArchived = false
                };
                await store.InsertCategoryAsync(category, cancellationToken);
                categoryMap[code] = category.Id;
                insertedCategories++;
            }
            else
            {
                categoryMap[code] = existing.Id;
            }
        }

        var familyMap = new Dictionary<string, string>(StringComparer.Ordinal);
        var insertedFamilies = 0;
        var skippedFamilies = 0;
        var orphanFamilies = 0;

        foreach (var row in families)
        {
            var serial = ParseSerial(Field(row, 0));
            var categoryCode = Field(row, 1);
            var familyCode = Field(row, 2);

            if (!categoryMap.TryGetValue(categoryCode, out var categoryId))
            {
                orphanFamilies++;
                continue;
            }

            if (familyCode.Length == 0)
            {
                warnings.Add("subcatg: blank family code skipped.");
                continue;
            }

            var key = categoryCode + "|" + familyCode;
            var existing = await store.FindFamilyByCodeAsync(categoryId, familyCode, cancellationToken);
            if (existing is not null)
            {
                familyMap[key] = existing.Id;
                skippedFamilies++;
                continue;
            }

            var family = new Family
            {
                CategoryId = categoryId,
                Code = familyCode,
                SearchKey = ArabicText.NormalizeForSearch(familyCode),
                Serial = serial,
                IntroducedBy = NullIfEmpty(Field(row, 3)),
                RecommendedBy = NullIfEmpty(Field(row, 4)),
                IntroducedOn = LegacyDateParser.Parse(Field(row, 5)),
                LegacyKey = key
            };

            await store.InsertFamilyAsync(family, cancellationToken);
            familyMap[key] = family.Id;
            insertedFamilies++;
        }

        var existingNames = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var insertedNames = 0;
        var skippedNames = 0;
        var orphanNames = 0;

        foreach (var row in names)
        {
            var categoryCode = Field(row, 0);
            var familyCode = Field(row, 1);
            var key = categoryCode + "|" + familyCode;

            if (!familyMap.TryGetValue(key, out var familyId))
            {
                orphanNames++;
                continue;
            }

            if (!existingNames.TryGetValue(familyId, out var familyNames))
            {
                familyNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (var existing in await store.GetNamesAsync(familyId, includeArchived: true, limit: int.MaxValue, cancellationToken: cancellationToken))
                {
                    familyNames.Add(existing.FullName);
                }

                existingNames[familyId] = familyNames;
            }

            var fullName = Field(row, 2);
            if (!familyNames.Add(fullName))
            {
                skippedNames++;
                continue;
            }

            var record = new NameRecord
            {
                FamilyId = familyId,
                FullName = fullName,
                Part1 = Field(row, 3),
                Part2 = NullIfEmpty(Field(row, 4)),
                Part3 = NullIfEmpty(Field(row, 5)),
                Part4 = NullIfEmpty(Field(row, 6)),
                Part5 = NullIfEmpty(Field(row, 7)),
                HonorificPrefix = Field(row, 8),
                HonorificSuffix = Field(row, 9),
                IsSelected = Field(row, 10) == "1",
                SearchKey = ArabicText.NormalizeForSearch(
                    $"{fullName} {Field(row, 3)} {Field(row, 4)} {Field(row, 5)} {Field(row, 6)} {Field(row, 7)}"),
                LegacyKey = key + "|" + fullName
            };

            await store.InsertNameAsync(record, cancellationToken);
            insertedNames++;
        }

        await store.CompleteLegacyBatchAsync(
            batchId,
            categories.Count + families.Count + names.Count,
            $"inserted={insertedCategories + insertedFamilies + insertedNames}; skipped={skippedFamilies + skippedNames}",
            cancellationToken);

        // The audit trail starts with the migration event itself: which batch, which source,
        // and how many rows were promoted. No record contents are written here.
        await store.InsertAuditAsync(
            new AuditEntry
            {
                Action = "import.complete",
                EntityType = "ImportBatch",
                EntityId = batchId,
                Summary = $"Imported {insertedCategories} categories, {insertedFamilies} families, {insertedNames} names from '{options.SourceName}'."
            },
            cancellationToken);

        return new LegacyImportReport(
            batchId,
            categories.Count,
            families.Count,
            names.Count,
            insertedCategories,
            insertedFamilies,
            insertedNames,
            skippedFamilies,
            skippedNames,
            orphanFamilies,
            orphanNames,
            warnings);
    }

    private async Task StageAsync(string batchId, string table, int ordinal, string[] row, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(row, JsonOptions);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\u001F", row)))).ToLowerInvariant();
        await store.AddLegacyRowAsync(batchId, table, ordinal, json, hash, cancellationToken);
    }

    private static string Field(string[] row, int index) => index < row.Length ? row[index] : string.Empty;

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    private static double ParseSerial(string value)
    {
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return 0;
    }

    private static string HashFiles(params string[] paths)
    {
        using var sha = SHA256.Create();
        var buffer = new List<byte>();
        foreach (var path in paths)
        {
            buffer.AddRange(SHA256.HashData(File.ReadAllBytes(path)));
        }

        return Convert.ToHexString(sha.ComputeHash(buffer.ToArray())).ToLowerInvariant();
    }

    /// <summary>
    /// Parses the SQL Anywhere <c>dbunload</c> ASCII format: comma-delimited,
    /// single-quoted fields, backslash escapes, CP1256 text.
    /// </summary>
    public static IReadOnlyList<string[]> ReadUnloadFile(string path, Encoding encoding)
    {
        var text = Decode(path, encoding);
        var rows = new List<string[]>();
        var first = true;
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.TrimEnd('\r');
            if (trimmed.Length == 0)
            {
                continue;
            }

            var fields = ParseLine(trimmed);

            // dbunload writes an optional header row (ctg, sn, full_name, ...). It is
            // metadata, not a record, so it must never be staged as source data.
            if (first && LooksLikeHeader(fields))
            {
                first = false;
                continue;
            }

            first = false;
            rows.Add(fields);
        }

        return rows;
    }

    private static readonly HashSet<string> KnownColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "ctg", "mark", "sn", "s_ctg", "intro_by", "recom_by", "intro_dt",
        "full_name", "name_1", "name_2", "name_3", "name_4", "name_5",
        "mr", "last_word"
    };

    private static string Decode(string path, Encoding fallback)
    {
        var bytes = File.ReadAllBytes(path);

        // The forensic extracts are UTF-8; raw dbunload output on this installation is
        // CP1256. Strict UTF-8 decoding distinguishes them without guessing.
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return fallback.GetString(bytes);
        }
    }

    private static bool LooksLikeHeader(IReadOnlyList<string> fields)
    {
        if (fields.Count == 0)
        {
            return false;
        }

        // Only treat the first row as a header when every field is a known dbunload
        // column name, so a genuine all-letters data row can never be dropped.
        return fields.All(field => KnownColumns.Contains(field));
    }

    public static string[] ParseLine(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var quote = '\0';

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];

            if (quote != '\0')
            {
                if (ch == '\\' && i + 1 < line.Length)
                {
                    i = Unescape(line, i, field);
                    continue;
                }

                if (ch == quote)
                {
                    if (i + 1 < line.Length && line[i + 1] == quote)
                    {
                        field.Append(quote);
                        i++;
                        continue;
                    }

                    quote = '\0';
                    continue;
                }

                field.Append(ch);
                continue;
            }

            switch (ch)
            {
                case '"':
                case '\'':
                    quote = ch;
                    break;
                case ',':
                    fields.Add(field.ToString());
                    field.Clear();
                    break;
                default:
                    field.Append(ch);
                    break;
            }
        }

        fields.Add(field.ToString());
        return fields.ToArray();
    }

    private static int Unescape(string line, int index, StringBuilder target)
    {
        var next = index + 1 < line.Length ? line[index + 1] : '\0';
        switch (next)
        {
            case 'n':
                target.Append('\n');
                return index + 1;
            case 't':
                target.Append('\t');
                return index + 1;
            case 'r':
                target.Append('\r');
                return index + 1;
            case '0':
                target.Append('\0');
                return index + 1;
            case '\\':
                target.Append('\\');
                return index + 1;
            case '\'':
                target.Append('\'');
                return index + 1;
            case 'x' when index + 3 < line.Length:
            {
                var hex = line.Substring(index + 2, 2);
                if (byte.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
                {
                    target.Append((char)value);
                    return index + 3;
                }

                target.Append(next);
                return index + 1;
            }
            default:
                target.Append(next);
                return index + 1;
        }
    }
}

public static class LegacyDateParser
{
    private static readonly string[] Months =
    {
        "jan", "feb", "mar", "apr", "may", "jun",
        "jul", "aug", "sep", "oct", "nov", "dec"
    };

    /// <summary>Parses the legacy <c>1988/oct/08 00:00</c> form and ISO dates.</summary>
    public static DateOnly? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();

        if (DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var iso))
        {
            return iso;
        }

        var space = text.IndexOf(' ');
        var datePart = space > 0 ? text[..space] : text;
        var pieces = datePart.Split('/');
        if (pieces.Length == 3 &&
            int.TryParse(pieces[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var year) &&
            int.TryParse(pieces[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var day))
        {
            var monthIndex = Array.FindIndex(Months, m => string.Equals(m, pieces[1], StringComparison.OrdinalIgnoreCase));
            if (monthIndex >= 0)
            {
                try
                {
                    return new DateOnly(year, monthIndex + 1, day);
                }
                catch (ArgumentOutOfRangeException)
                {
                    return null;
                }
            }
        }

        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return DateOnly.FromDateTime(parsed);
        }

        return null;
    }
}
