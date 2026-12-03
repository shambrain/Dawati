using System.Globalization;
using System.Text;

namespace DawatiHub.ObjectDisposition;

/// <summary>
/// Joins the extracted PowerBuilder object inventory with an explicit disposition rule per
/// object stem, and fails when any of the 297 rows is unaccounted for.
///
/// The tool is the completeness proof: a hand-written table can silently omit a row, while this
/// exits non-zero unless every inventory row has exactly one rule and every rule is used.
///
/// Usage: ObjectDisposition &lt;inventory.csv&gt; &lt;rules.csv&gt; &lt;output.csv&gt;
/// </summary>
public static class Program
{
    private static readonly string[] AllowedDispositions =
    {
        "REIMPLEMENTED",
        "REIMPLEMENTED-EXTENDED",
        "OPEN",
        "BLOCKED-OWNER",
        "RETIRED",
        "NOT-APPLICABLE"
    };

    public static int Main(string[] args)
    {
        if (args.Length < 3)
        {
            Console.Error.WriteLine("usage: ObjectDisposition <inventory.csv> <rules.csv> <output.csv>");
            return 2;
        }

        var inventoryPath = Path.GetFullPath(args[0]);
        var rulesPath = Path.GetFullPath(args[1]);
        var outputPath = Path.GetFullPath(args[2]);

        var inventory = ReadCsv(inventoryPath);
        var rules = ReadCsv(rulesPath);

        if (inventory.Count == 0 || rules.Count == 0)
        {
            Console.Error.WriteLine("empty inventory or empty rules file");
            return 3;
        }

        var errors = new List<string>();

        var ruleByStem = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var rule in rules)
        {
            var stem = rule.GetValueOrDefault("stem") ?? string.Empty;
            if (stem.Length == 0)
            {
                errors.Add("a rule has no stem");
                continue;
            }

            if (!ruleByStem.TryAdd(stem, rule))
            {
                errors.Add($"duplicate rule for stem '{stem}'");
            }

            var disposition = rule.GetValueOrDefault("disposition") ?? string.Empty;
            if (!AllowedDispositions.Contains(disposition, StringComparer.Ordinal))
            {
                errors.Add($"stem '{stem}' has unknown disposition '{disposition}'");
            }
        }

        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var output = new List<string>
        {
            "library,index,name,extension,stem,object_kind,payload_kind,disposition,modern_equivalent,evidence,note"
        };

        foreach (var row in inventory)
        {
            var name = row.GetValueOrDefault("name") ?? string.Empty;
            var stem = Path.GetFileNameWithoutExtension(name);
            if (stem.Length == 0)
            {
                errors.Add("an inventory row has no object name");
                continue;
            }

            if (!ruleByStem.TryGetValue(stem, out var rule))
            {
                errors.Add($"no disposition rule for object '{name}'");
                continue;
            }

            used.Add(stem);

            var extension = row.GetValueOrDefault("extension") ?? Path.GetExtension(name);
            output.Add(string.Join(",",
                Csv(row.GetValueOrDefault("library")),
                Csv(row.GetValueOrDefault("index")),
                Csv(name),
                Csv(extension),
                Csv(stem),
                Csv(rule.GetValueOrDefault("object_kind")),
                Csv(PayloadKind(extension)),
                Csv(rule.GetValueOrDefault("disposition")),
                Csv(rule.GetValueOrDefault("modern_equivalent")),
                Csv(rule.GetValueOrDefault("evidence")),
                Csv(rule.GetValueOrDefault("note"))));
        }

        foreach (var stem in ruleByStem.Keys.Where(k => !used.Contains(k)))
        {
            errors.Add($"rule for stem '{stem}' matches no inventory row");
        }

        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                Console.Error.WriteLine("error: " + error);
            }

            Console.Error.WriteLine($"{errors.Count} problem(s); output not written");
            return 4;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllLines(outputPath, output, new UTF8Encoding(false));

        Console.WriteLine($"inventory rows  {inventory.Count}");
        Console.WriteLine($"rules           {ruleByStem.Count}");
        Console.WriteLine($"output          {outputPath}");
        Console.WriteLine();

        foreach (var group in output.Skip(1)
                     .Select(line => SplitCsvLine(line)[7])
                     .GroupBy(d => d, StringComparer.Ordinal)
                     .OrderByDescending(g => g.Count()))
        {
            Console.WriteLine($"{group.Key,-22} {group.Count(),4}");
        }

        return 0;
    }

    /// <summary>Source text, compiled object, or an opaque binary blob.</summary>
    private static string PayloadKind(string extension) => extension.ToLowerInvariant() switch
    {
        ".sra" or ".srf" or ".srj" or ".srm" or ".srd" or ".srw" or ".srs" => "source",
        ".dwo" or ".win" or ".men" or ".apl" or ".pra" or ".fun" => "compiled",
        ".bin" => "binary",
        _ => "unknown"
    };

    private static List<Dictionary<string, string>> ReadCsv(string path)
    {
        var lines = File.ReadAllLines(path, Encoding.UTF8);
        if (lines.Length == 0)
        {
            return new List<Dictionary<string, string>>();
        }

        var header = SplitCsvLine(lines[0]);
        var rows = new List<Dictionary<string, string>>();

        foreach (var line in lines.Skip(1))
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

    /// <summary>Minimal RFC 4180 reader: quoted cells, doubled quotes, embedded commas.</summary>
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

    private static string Csv(string? value)
    {
        value ??= string.Empty;
        return value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}
