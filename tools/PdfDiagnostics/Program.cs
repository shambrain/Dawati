using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DawatiHub.PdfDiagnostics;

/// <summary>
/// Structural inspection of a PDF's text layer, with no third-party dependency.
///
/// It answers one question with evidence: when a PDF reader copies or searches Arabic text,
/// what Unicode does the document claim each glyph means? A correct document maps shaped glyphs
/// back to the stored base letters (U+0600..U+06FF). A defective one maps them to Arabic
/// presentation forms (U+FB50..U+FDFF, U+FE70..U+FEFF), which look right but do not compare
/// equal to the stored string.
///
/// Usage: PdfDiagnostics &lt;file.pdf&gt; [output.json]
/// </summary>
public static class Program
{
    private static readonly Regex ObjectHeader = new(@"(?m)^(\d+)\s+(\d+)\s+obj\b", RegexOptions.Compiled);
    private static readonly Regex ToUnicodeRef = new(@"/ToUnicode\s+(\d+)\s+\d+\s+R", RegexOptions.Compiled);
    private static readonly Regex BaseFont = new(@"/BaseFont\s*/([^\s/<>\[\]()]+)", RegexOptions.Compiled);
    private static readonly Regex Subtype = new(@"/Subtype\s*/([^\s/<>\[\]()]+)", RegexOptions.Compiled);

    public static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("usage: PdfDiagnostics <file.pdf> [output.json]");
            return 2;
        }

        var path = Path.GetFullPath(args[0]);
        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"file not found: {path}");
            return 3;
        }

        var bytes = File.ReadAllBytes(path);
        var latin = Encoding.Latin1.GetString(bytes);
        var objects = ParseObjects(latin, bytes);

        var producer = Match(latin, @"/Producer\s*\(([^)]*)\)");
        var creator = Match(latin, @"/Creator\s*\(([^)]*)\)");
        var pageCount = Regex.Matches(latin, @"/Type\s*/Page\b").Count;

        var fonts = new List<FontReport>();
        foreach (var (number, pdfObject) in objects)
        {
            var body = pdfObject.Body;
            if (!Regex.IsMatch(body, @"/Type\s*/Font\b"))
            {
                continue;
            }

            var baseFont = BaseFont.Match(body) is { Success: true } bf ? bf.Groups[1].Value : null;
            var subtype = Subtype.Match(body) is { Success: true } st ? st.Groups[1].Value : null;
            var toUnicode = ToUnicodeRef.Match(body);

            var mapping = toUnicode.Success && objects.TryGetValue(int.Parse(toUnicode.Groups[1].Value, CultureInfo.InvariantCulture), out var cmap)
                ? ParseCMap(cmap.Stream)
                : null;

            fonts.Add(new FontReport(
                number,
                baseFont,
                subtype,
                body.Contains("/Identity-H", StringComparison.Ordinal),
                toUnicode.Success,
                mapping));
        }

        var allMappings = fonts.Where(f => f.Mapping is not null).SelectMany(f => f.Mapping!.Mappings).ToList();
        var baseArabic = allMappings.Count(m => IsBaseArabic(m.Value));
        var presentation = allMappings.Count(m => IsPresentationForm(m.Value));
        var ascii = allMappings.Count(m => m.Value < 0x80);
        var other = allMappings.Count - baseArabic - presentation - ascii;

        var verdict = presentation > 0
            ? "DEFECTIVE: glyphs map to Arabic presentation forms, so copy/search returns shaped characters"
            : baseArabic > 0
                ? "CORRECT: glyphs map to base Arabic letters"
                : "NO ARABIC: the document contains no Arabic ToUnicode mappings";

        var report = new
        {
            file = path,
            bytes = bytes.Length,
            sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)),
            producer,
            creator,
            pageCount,
            fonts = fonts.Select(f => new
            {
                f.Number,
                f.BaseFont,
                f.Subtype,
                identityH = f.IdentityH,
                hasToUnicode = f.HasToUnicode,
                mappings = f.Mapping?.Mappings.Count ?? 0,
                baseArabic = f.Mapping?.Mappings.Count(m => IsBaseArabic(m.Value)) ?? 0,
                presentationForms = f.Mapping?.Mappings.Count(m => IsPresentationForm(m.Value)) ?? 0,
                ascii = f.Mapping?.Mappings.Count(m => m.Value < 0x80) ?? 0,
                samples = (f.Mapping?.Mappings ?? new List<Mapping>())
                    .Where(m => m.Value >= 0x80)
                    .Take(8)
                    .Select(m => $"<{m.Code:X4}> <{m.Value:X4}> U+{m.Value:X4}")
                    .ToArray()
            }).ToArray(),
            totals = new
            {
                mappings = allMappings.Count,
                baseArabic,
                presentationForms = presentation,
                ascii,
                other
            },
            verdict
        };

        Console.WriteLine($"file            {path}");
        Console.WriteLine($"bytes           {bytes.Length:N0}");
        Console.WriteLine($"producer        {producer}");
        Console.WriteLine($"pages           {pageCount}");
        Console.WriteLine($"fonts           {fonts.Count}");
        Console.WriteLine();
        Console.WriteLine($"{"font",-32} {"type",-12} {"tounicode",-10} {"maps",5} {"base",5} {"present",7} {"ascii",5}");
        foreach (var font in fonts)
        {
            Console.WriteLine(
                $"{Trim(font.BaseFont),-32} {Trim(font.Subtype),-12} {(font.HasToUnicode ? "yes" : "no"),-10} " +
                $"{font.Mapping?.Mappings.Count ?? 0,5} " +
                $"{font.Mapping?.Mappings.Count(m => IsBaseArabic(m.Value)) ?? 0,5} " +
                $"{font.Mapping?.Mappings.Count(m => IsPresentationForm(m.Value)) ?? 0,7} " +
                $"{font.Mapping?.Mappings.Count(m => m.Value < 0x80) ?? 0,5}");
        }

        Console.WriteLine();
        Console.WriteLine($"mappings        {allMappings.Count}");
        Console.WriteLine($"base Arabic     {baseArabic}");
        Console.WriteLine($"presentation    {presentation}");
        Console.WriteLine($"ASCII           {ascii}");
        Console.WriteLine($"other           {other}");
        Console.WriteLine($"verdict         {verdict}");

        if (args.Length >= 2)
        {
            var output = Path.GetFullPath(args[1]);
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.WriteAllText(
                output,
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }),
                new UTF8Encoding(false));
            Console.WriteLine($"report          {output}");
        }

        return 0;
    }

    private sealed record Mapping(int Code, int Value);

    private sealed record CMap(List<Mapping> Mappings);

    private sealed record FontReport(
        int Number,
        string? BaseFont,
        string? Subtype,
        bool IdentityH,
        bool HasToUnicode,
        CMap? Mapping);

    private sealed record PdfObject(string Body, byte[] Stream);

    private static Dictionary<int, PdfObject> ParseObjects(string latin, byte[] bytes)
    {
        var matches = ObjectHeader.Matches(latin);
        var objects = new Dictionary<int, PdfObject>();

        for (var i = 0; i < matches.Count; i++)
        {
            var number = int.Parse(matches[i].Groups[1].Value, CultureInfo.InvariantCulture);
            var start = matches[i].Index;
            var end = i + 1 < matches.Count ? matches[i + 1].Index : latin.Length;
            var body = latin[start..end];

            var stream = Array.Empty<byte>();
            var streamIndex = body.IndexOf("stream", StringComparison.Ordinal);
            if (streamIndex >= 0)
            {
                var dataStart = start + streamIndex + "stream".Length;
                if (dataStart < latin.Length && latin[dataStart] == '\r') dataStart++;
                if (dataStart < latin.Length && latin[dataStart] == '\n') dataStart++;

                var dataEnd = latin.IndexOf("endstream", dataStart, StringComparison.Ordinal);
                if (dataEnd > dataStart)
                {
                    stream = bytes[dataStart..dataEnd];
                }
            }

            objects[number] = new PdfObject(body, stream);
        }

        return objects;
    }

    private static CMap ParseCMap(byte[] raw)
    {
        var content = Inflate(raw);
        var mappings = new List<Mapping>();

        foreach (Match block in Regex.Matches(content, @"beginbfchar(.*?)endbfchar", RegexOptions.Singleline))
        {
            var tokens = Regex.Matches(block.Groups[1].Value, @"<([0-9A-Fa-f]+)>")
                .Select(m => m.Groups[1].Value)
                .ToList();

            for (var i = 0; i + 1 < tokens.Count; i += 2)
            {
                if (int.TryParse(tokens[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
                {
                    foreach (var value in Utf16Be(tokens[i + 1]))
                    {
                        mappings.Add(new Mapping(code, value));
                    }
                }
            }
        }

        foreach (Match block in Regex.Matches(content, @"beginbfrange(.*?)endbfrange", RegexOptions.Singleline))
        {
            var text = block.Groups[1].Value;
            foreach (Match range in Regex.Matches(text, @"<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>\s*<([0-9A-Fa-f]+)>"))
            {
                if (!int.TryParse(range.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var lo) ||
                    !int.TryParse(range.Groups[2].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hi) ||
                    !int.TryParse(range.Groups[3].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var start))
                {
                    continue;
                }

                hi = Math.Min(hi, lo + 512);
                for (var value = lo; value <= hi; value++)
                {
                    mappings.Add(new Mapping(value, start + (value - lo)));
                }
            }
        }

        return new CMap(mappings);
    }

    private static IEnumerable<int> Utf16Be(string hex)
    {
        for (var i = 0; i + 4 <= hex.Length; i += 4)
        {
            if (int.TryParse(hex.AsSpan(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var unit))
            {
                yield return unit;
            }
        }
    }

    private static string Inflate(byte[] raw)
    {
        try
        {
            using var input = new MemoryStream(raw);
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            zlib.CopyTo(output);
            return Encoding.Latin1.GetString(output.ToArray());
        }
        catch
        {
            return Encoding.Latin1.GetString(raw);
        }
    }

    private static bool IsBaseArabic(int value) => value is >= 0x0600 and <= 0x06FF;

    private static bool IsPresentationForm(int value) =>
        value is >= 0xFB50 and <= 0xFDFF or >= 0xFE70 and <= 0xFEFF;

    private static string? Match(string text, string pattern)
    {
        var match = Regex.Match(text, pattern);
        return match.Success ? match.Groups[1].Value : null;
    }

    private static string Trim(string? value) => value is null ? "-" : value.Length <= 30 ? value : value[..30];
}
