using System.IO.Compression;
using System.Text;

namespace DawatiHub.Tests;

/// <summary>
/// Minimal, dependency-free inspection of the PDF text layer.
///
/// A PDF produced from HTML by a browser stores text as glyph ids plus a /ToUnicode CMap that
/// maps each glyph back to a Unicode code point. If that mapping is missing (or maps to
/// something other than the stored Arabic letters), copy/search/extract in a PDF reader returns
/// nothing usable. This helper decompresses the CMap streams and returns every Unicode code
/// point the document claims to contain, so a test can assert on real output instead of on the
/// HTML that fed the renderer.
/// </summary>
internal static class PdfTextLayer
{
    public static IReadOnlySet<int> MappedCodePoints(byte[] pdf)
    {
        var found = new HashSet<int>();
        var latin = Encoding.Latin1.GetString(pdf);

        var index = 0;
        while ((index = latin.IndexOf("stream", index, StringComparison.Ordinal)) >= 0)
        {
            var dataStart = index + "stream".Length;
            if (dataStart < latin.Length && latin[dataStart] == '\r') dataStart++;
            if (dataStart < latin.Length && latin[dataStart] == '\n') dataStart++;

            var dataEnd = latin.IndexOf("endstream", dataStart, StringComparison.Ordinal);
            if (dataEnd < 0) break;

            var raw = pdf.AsSpan(dataStart, dataEnd - dataStart).ToArray();
            index = dataEnd + "endstream".Length;

            string content;
            try
            {
                using var input = new MemoryStream(raw);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();
                zlib.CopyTo(output);
                content = Encoding.Latin1.GetString(output.ToArray());
            }
            catch
            {
                // Not a Flate stream (fonts, images). Not relevant here.
                continue;
            }

            if (!content.Contains("beginbfchar", StringComparison.Ordinal) &&
                !content.Contains("beginbfrange", StringComparison.Ordinal))
            {
                continue;
            }

            CollectCharMappings(content, found);
            CollectRangeMappings(content, found);
        }

        return found;
    }

    /// <summary>True when the document declares a page of the given physical size in points.</summary>
    public static int PageCount(byte[] pdf)
        => System.Text.RegularExpressions.Regex.Matches(
            Encoding.Latin1.GetString(pdf),
            @"/Type\s*/Page\b").Count;

    public static bool HasMediaBox(byte[] pdf, double widthPt, double heightPt, double tolerancePt = 1.5)
    {
        var latin = Encoding.Latin1.GetString(pdf);
        var index = 0;
        while ((index = latin.IndexOf("/MediaBox", index, StringComparison.Ordinal)) >= 0)
        {
            var open = latin.IndexOf('[', index);
            var close = open < 0 ? -1 : latin.IndexOf(']', open);
            if (open < 0 || close < 0) return false;

            var parts = latin.Substring(open + 1, close - open - 1)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 4 &&
                double.TryParse(parts[2], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var w) &&
                double.TryParse(parts[3], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var h) &&
                Math.Abs(w - widthPt) <= tolerancePt &&
                Math.Abs(h - heightPt) <= tolerancePt)
            {
                return true;
            }

            index = close;
        }

        return false;
    }

    private static void CollectCharMappings(string content, HashSet<int> found)
    {
        foreach (var block in Blocks(content, "beginbfchar", "endbfchar"))
        {
            var hex = HexTokens(block);
            // Pairs of <source> <destination>.
            for (var i = 0; i + 1 < hex.Length; i += 2)
            {
                AddDestination(hex[i + 1], found);
            }
        }
    }

    private static void CollectRangeMappings(string content, HashSet<int> found)
    {
        foreach (var block in Blocks(content, "beginbfrange", "endbfrange"))
        {
            var tokens = block.Split(new[] { '<', '>', ' ', '\r', '\n', '\t' },
                StringSplitOptions.RemoveEmptyEntries);

            for (var i = 0; i + 2 < tokens.Length; i += 3)
            {
                if (!int.TryParse(tokens[i], System.Globalization.NumberStyles.HexNumber, null, out var lo) ||
                    !int.TryParse(tokens[i + 1], System.Globalization.NumberStyles.HexNumber, null, out var hi) ||
                    !int.TryParse(tokens[i + 2], System.Globalization.NumberStyles.HexNumber, null, out var start))
                {
                    continue;
                }

                lo = Math.Min(lo, 0xFFFF);
                hi = Math.Min(hi, lo + 512);
                for (var value = lo; value <= hi; value++)
                {
                    found.Add(start + (value - lo));
                }
            }
        }
    }

    private static IEnumerable<string> Blocks(string content, string open, string close)
    {
        var index = 0;
        while ((index = content.IndexOf(open, index, StringComparison.Ordinal)) >= 0)
        {
            var end = content.IndexOf(close, index + open.Length, StringComparison.Ordinal);
            if (end < 0) yield break;
            yield return content.Substring(index + open.Length, end - index - open.Length);
            index = end + close.Length;
        }
    }

    private static string[] HexTokens(string block)
    {
        var tokens = new List<string>();
        var index = 0;
        while ((index = block.IndexOf('<', index)) >= 0)
        {
            var end = block.IndexOf('>', index + 1);
            if (end < 0) break;
            tokens.Add(block.Substring(index + 1, end - index - 1).Trim());
            index = end + 1;
        }

        return tokens.ToArray();
    }

    private static void AddDestination(string hex, HashSet<int> found)
    {
        // Destination strings are UTF-16BE code units, possibly several per glyph.
        for (var i = 0; i + 3 < hex.Length + 1 && i + 4 <= hex.Length; i += 4)
        {
            if (int.TryParse(hex.AsSpan(i, 4), System.Globalization.NumberStyles.HexNumber, null, out var unit))
            {
                found.Add(unit);
            }
        }
    }
}
