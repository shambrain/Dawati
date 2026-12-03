using System.Globalization;
using System.Text;
using UglyToad.PdfPig;

namespace DawatiHub.PdfExtract;

/// <summary>
/// Extracts text from a PDF with PdfPig and reports what a reader would actually get.
///
/// This is the second, independent extractor: the first is a direct structural read of the
/// /ToUnicode CMaps in <c>tools/PdfDiagnostics</c>, the third is Microsoft Word's PDF import.
/// Agreement between three unrelated implementations is what makes the measurement credible.
///
/// Usage: PdfExtract &lt;file.pdf&gt; [--expect &lt;text&gt;] [--json &lt;output.json&gt;]
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("usage: PdfExtract <file.pdf> [--expect <text>] [--json <output.json>]");
            return 2;
        }

        var path = Path.GetFullPath(args[0]);
        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"file not found: {path}");
            return 3;
        }

        string? expect = null;
        string? json = null;
        string? textOut = null;
        for (var i = 1; i < args.Length; i++)
        {
            if (args[i] == "--expect" && i + 1 < args.Length) expect = args[++i];
            else if (args[i] == "--json" && i + 1 < args.Length) json = args[++i];
            else if (args[i] == "--text-out" && i + 1 < args.Length) textOut = args[++i];
        }

        var pages = new List<string>();
        using (var document = PdfDocument.Open(path))
        {
            foreach (var page in document.GetPages())
            {
                pages.Add(page.Text);
            }
        }

        var text = string.Concat(pages);
        var codePoints = text.EnumerateRunes().Select(r => r.Value).ToList();
        var baseArabic = codePoints.Count(IsBaseArabic);
        var presentation = codePoints.Count(IsPresentationForm);
        var ascii = codePoints.Count(c => c < 0x80);
        var replacement = codePoints.Count(c => c == 0xFFFD);

        var exact = expect is not null && string.Equals(text, expect, StringComparison.Ordinal);
        var contains = expect is not null && text.Contains(expect, StringComparison.Ordinal);

        Console.WriteLine($"file            {path}");
        Console.WriteLine($"pages           {pages.Count}");
        Console.WriteLine($"characters      {codePoints.Count}");
        Console.WriteLine($"base Arabic     {baseArabic}");
        Console.WriteLine($"presentation    {presentation}");
        Console.WriteLine($"ASCII           {ascii}");
        Console.WriteLine($"replacement     {replacement}");

        if (expect is not null)
        {
            Console.WriteLine($"expected chars  {expect.Length}");
            Console.WriteLine($"exact match     {exact}");
            Console.WriteLine($"contains        {contains}");
        }

        // Print code points, never the text itself: the input may contain real names.
        Console.WriteLine($"first 40        {string.Join(' ', codePoints.Take(40).Select(c => $"U+{c:X4}"))}");

        var verdict = presentation > 0 && baseArabic == 0
            ? "DEFECTIVE: extraction returns Arabic presentation forms only"
            : baseArabic > 0 && presentation == 0
                ? "CORRECT: extraction returns base Arabic letters"
                : presentation > 0
                    ? "MIXED: extraction returns both base letters and presentation forms"
                    : "NO ARABIC: no Arabic code points were extracted";

        Console.WriteLine($"verdict         {verdict}");

        if (textOut is not null)
        {
            var output = Path.GetFullPath(textOut);
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.WriteAllText(output, text, new UTF8Encoding(false));
            Console.WriteLine($"text            {output}");
        }

        if (json is not null)
        {
            var output = Path.GetFullPath(json);
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.WriteAllText(
                output,
                System.Text.Json.JsonSerializer.Serialize(
                    new
                    {
                        file = path,
                        pages = pages.Count,
                        characters = codePoints.Count,
                        baseArabic,
                        presentationForms = presentation,
                        ascii,
                        replacement,
                        expectLength = expect?.Length,
                        exactMatch = expect is null ? (bool?)null : exact,
                        contains = expect is null ? (bool?)null : contains,
                        verdict
                    },
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true }),
                new UTF8Encoding(false));
            Console.WriteLine($"report          {output}");
        }

        return 0;
    }

    private static bool IsBaseArabic(int value) => value is >= 0x0600 and <= 0x06FF;

    private static bool IsPresentationForm(int value) =>
        value is >= 0xFB50 and <= 0xFDFF or >= 0xFE70 and <= 0xFEFF;
}
