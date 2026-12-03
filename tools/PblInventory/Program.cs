using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DawatiHub.PblInventory;

/// <summary>
/// Read-only extractor for PowerBuilder 6 PBL libraries.
///
/// The layout was derived from the sealed copy of MARRIAGE.PBL and verified against the
/// documented payload totals (root 560,684 bytes / 103 entries). The library is opened with
/// FileAccess.Read and FileShare.Read only; nothing is ever written back.
///
/// Structure:
///   block 0        "HDR*" + "PowerBuilder" + version ("0600")
///   directory      one or more "NOD*" nodes chained by a uint32 at +4
///   entry          "ENT*" + version, then
///                    +9  type code (3 bytes)
///                    +12 payload size (uint32)
///                    +16 write stamp (6 bytes)
///                    +22 name length including NUL (uint16)
///                    +24 name (ASCII)
///   data page      "DAT*" + next page offset (uint32) + used bytes (uint16) + 502-byte payload
///
/// An object's payload is the concatenation of its page chain and the chain length equals the
/// declared size. Chains are matched to entries by size, then disambiguated by looking for the
/// object name inside the decoded payload, because a few objects share an identical size.
/// </summary>
public static class Program
{
    private const int BlockSize = 512;
    private const int PageHeaderSize = 10;
    private const int PayloadPerPage = BlockSize - PageHeaderSize;

    private static readonly Encoding Cp1256 = CodePagesEncodingProvider.Instance.GetEncoding(1256)!;

    public static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("usage: PblInventory <library.pbl> <output-directory> [--name <library-label>]");
            return 2;
        }

        var libraryPath = Path.GetFullPath(args[0]);
        var outputDirectory = Path.GetFullPath(args[1]);
        var label = args.Length >= 4 && args[2] == "--name"
            ? args[3]
            : Path.GetFileNameWithoutExtension(libraryPath);

        if (!File.Exists(libraryPath))
        {
            Console.Error.WriteLine($"library not found: {libraryPath}");
            return 3;
        }

        var bytes = ReadOnly(libraryPath);
        var sha256 = Convert.ToHexString(SHA256.HashData(bytes));
        var entries = ReadEntries(bytes);
        var pages = ReadPages(bytes);

        if (entries.Count == 0 || pages.Count == 0)
        {
            Console.Error.WriteLine("no entries or no data pages were found; the file is not a PB6 PBL");
            return 4;
        }

        var chains = MaterialiseChains(bytes, pages);
        var assignments = Assign(entries, chains);
        WriteOutputs(outputDirectory, label, libraryPath, bytes.Length, sha256, assignments);

        var ambiguous = assignments.Count(a => a.Ambiguous);
        Console.WriteLine($"library      {label}");
        Console.WriteLine($"input        {libraryPath}");
        Console.WriteLine($"size         {bytes.Length:N0} bytes");
        Console.WriteLine($"sha256       {sha256}");
        Console.WriteLine($"entries      {entries.Count}");
        Console.WriteLine($"chains       {chains.Count}");
        Console.WriteLine($"payload      {assignments.Sum(a => (long)a.Chain.Bytes):N0} bytes");
        Console.WriteLine($"text/binary  {assignments.Count(a => a.IsText)}/{assignments.Count(a => !a.IsText)}");
        Console.WriteLine($"ambiguous    {ambiguous}");
        Console.WriteLine($"output       {outputDirectory}");
        return ambiguous == 0 ? 0 : 1;
    }

    private sealed record Entry(int Index, int Offset, string Name, int Size, int TypeCode);

    private sealed record Page(int Offset, long Next, int Used);

    private sealed record Chain(int Head, int PageCount, byte[] Payload)
    {
        public int Bytes => Payload.Length;
    }

    private sealed record Assignment(
        Entry Entry,
        Chain Chain,
        string Sha256,
        string? TextSha256,
        bool IsText,
        bool Ambiguous,
        int Candidates);

    private static byte[] ReadOnly(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static List<Entry> ReadEntries(byte[] bytes)
    {
        var entries = new List<Entry>();
        for (var i = 0; i <= bytes.Length - 24; i++)
        {
            if (bytes[i] != (byte)'E' || bytes[i + 1] != (byte)'N' || bytes[i + 2] != (byte)'T' || bytes[i + 3] != (byte)'*')
            {
                continue;
            }

            var nameLength = BitConverter.ToUInt16(bytes, i + 22);
            if (nameLength is < 2 or > 255 || i + 24 + nameLength > bytes.Length)
            {
                continue;
            }

            var name = Encoding.ASCII.GetString(bytes, i + 24, nameLength - 1);
            if (name.Length == 0 || name.Any(c => c < 32 || c > 126))
            {
                continue;
            }

            entries.Add(new Entry(
                entries.Count + 1,
                i,
                name,
                (int)BitConverter.ToUInt32(bytes, i + 12),
                bytes[i + 9] << 16 | bytes[i + 10] << 8 | bytes[i + 11]));
        }

        return entries;
    }

    private static Dictionary<int, Page> ReadPages(byte[] bytes)
    {
        var pages = new Dictionary<int, Page>();
        for (var offset = BlockSize; offset <= bytes.Length - PageHeaderSize; offset += BlockSize)
        {
            if (bytes[offset] != (byte)'D' || bytes[offset + 1] != (byte)'A' ||
                bytes[offset + 2] != (byte)'T' || bytes[offset + 3] != (byte)'*')
            {
                continue;
            }

            var used = BitConverter.ToUInt16(bytes, offset + 8);
            if (used > PayloadPerPage)
            {
                continue;
            }

            pages[offset] = new Page(offset, BitConverter.ToUInt32(bytes, offset + 4), used);
        }

        return pages;
    }

    private static List<Chain> MaterialiseChains(byte[] bytes, Dictionary<int, Page> pages)
    {
        var referenced = new HashSet<long>(pages.Values.Where(p => p.Next != 0).Select(p => p.Next));
        var chains = new List<Chain>();

        foreach (var head in pages.Keys.Where(k => !referenced.Contains(k)).OrderBy(k => k))
        {
            var payload = new MemoryStream();
            var seen = new HashSet<int>();
            var current = (long)head;
            var count = 0;

            while (current != 0 && pages.TryGetValue((int)current, out var page) && seen.Add(page.Offset))
            {
                var take = Math.Min(page.Used, bytes.Length - (page.Offset + PageHeaderSize));
                if (take > 0)
                {
                    payload.Write(bytes, page.Offset + PageHeaderSize, take);
                }

                count++;
                current = page.Next;
            }

            chains.Add(new Chain(head, count, payload.ToArray()));
        }

        return chains;
    }

    private static List<Assignment> Assign(List<Entry> entries, List<Chain> chains)
    {
        var used = new HashSet<int>();
        var assignments = new Assignment?[entries.Count];

        // Pass 1: an entry whose size matches exactly one unused chain is unambiguous.
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var candidates = chains.Where(c => !used.Contains(c.Head) && c.Bytes == entry.Size).ToList();
            if (candidates.Count == 1)
            {
                used.Add(candidates[0].Head);
                assignments[i] = Describe(entry, candidates[0], ambiguous: false, candidates: 1);
            }
        }

        // Pass 2: remaining entries, resolved by name evidence inside the payload.
        for (var i = 0; i < entries.Count; i++)
        {
            if (assignments[i] is not null)
            {
                continue;
            }

            var entry = entries[i];
            var candidates = chains.Where(c => !used.Contains(c.Head) && c.Bytes == entry.Size).ToList();
            var stem = Path.GetFileNameWithoutExtension(entry.Name);
            var ranked = candidates
                .Select(c => (Chain: c, Score: Score(c.Payload, stem)))
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Chain.Head)
                .ToList();

            if (ranked.Count == 0)
            {
                // No chain of this size remains. Record the gap instead of inventing a payload.
                assignments[i] = new Assignment(
                    entry,
                    new Chain(-1, 0, Array.Empty<byte>()),
                    string.Empty,
                    null,
                    false,
                    true,
                    0);
                continue;
            }

            var chosen = ranked[0].Chain;
            used.Add(chosen.Head);
            var ambiguous = ranked.Count > 1 && ranked[0].Score == ranked[1].Score;
            assignments[i] = Describe(entry, chosen, ambiguous, candidates.Count);
        }

        return assignments.Select(a => a!).ToList();
    }

    private static Assignment Describe(Entry entry, Chain chain, bool ambiguous, int candidates)
    {
        var sha = Convert.ToHexString(SHA256.HashData(chain.Payload));
        var text = TryDecodeText(entry.Name, chain.Payload);
        return new Assignment(
            entry,
            chain,
            sha,
            text is null ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))),
            text is not null,
            ambiguous,
            candidates);
    }

    private static int Score(byte[] payload, string stem)
    {
        if (payload.Length == 0)
        {
            return 0;
        }

        // Source objects are CP1256 text; compiled objects are binary but still carry the object
        // name, in ASCII or UTF-16LE, inside their header. Both are searched so that two objects
        // with an identical size can still be told apart.
        var score = 0;
        var latin1 = Cp1256.GetString(payload);
        if (latin1.Contains(stem, StringComparison.OrdinalIgnoreCase))
        {
            score += 10;
        }

        var utf16 = Encoding.Unicode.GetString(payload);
        if (utf16.Contains(stem, StringComparison.OrdinalIgnoreCase))
        {
            score += 6;
        }

        var lower = latin1.ToLowerInvariant();
        if (lower.Contains("global type") || lower.Contains("forward") ||
            lower.Contains("release 6") || lower.Contains("global function"))
        {
            score += 3;
        }

        return score;
    }

    private static string? TryDecodeText(string name, byte[] payload)
    {
        var extension = Path.GetExtension(name).ToLowerInvariant();
        if (extension is ".dwo" or ".win" or ".men" or ".apl" or ".bin" or ".pbd")
        {
            return null;
        }

        // Every payload is terminated by a single NUL byte; strip it, then require the rest to be
        // NUL-free before treating the object as source text.
        var length = payload.Length;
        while (length > 0 && payload[length - 1] == 0)
        {
            length--;
        }

        return payload.Take(length).Any(b => b == 0) ? null : Cp1256.GetString(payload, 0, length);
    }

    private static void WriteOutputs(
        string outputDirectory,
        string label,
        string libraryPath,
        int librarySize,
        string librarySha,
        List<Assignment> assignments)
    {
        var objectsDirectory = Path.Combine(outputDirectory, "objects");
        Directory.CreateDirectory(objectsDirectory);

        using (var csv = new StreamWriter(Path.Combine(outputDirectory, "inventory.csv"), false, new UTF8Encoding(false)))
        {
            csv.WriteLine("library,index,name,extension,type_code,declared_size,chain_head,pages,payload_bytes,payload_sha256,text_sha256,is_text,ambiguous,candidates");

            foreach (var assignment in assignments)
            {
                var entry = assignment.Entry;
                csv.WriteLine(string.Join(",",
                    Csv(label),
                    entry.Index.ToString(CultureInfo.InvariantCulture),
                    Csv(entry.Name),
                    Csv(Path.GetExtension(entry.Name)),
                    entry.TypeCode.ToString(CultureInfo.InvariantCulture),
                    entry.Size.ToString(CultureInfo.InvariantCulture),
                    assignment.Chain.Head.ToString(CultureInfo.InvariantCulture),
                    assignment.Chain.PageCount.ToString(CultureInfo.InvariantCulture),
                    assignment.Chain.Bytes.ToString(CultureInfo.InvariantCulture),
                    assignment.Sha256,
                    assignment.TextSha256 ?? string.Empty,
                    assignment.IsText ? "true" : "false",
                    assignment.Ambiguous ? "true" : "false",
                    assignment.Candidates.ToString(CultureInfo.InvariantCulture)));
            }
        }

        foreach (var assignment in assignments.Where(a => a.Chain.Payload.Length > 0))
        {
            var safeName = assignment.Entry.Name.Replace('/', '_').Replace('\\', '_');
            var target = Path.Combine(objectsDirectory, safeName);
            if (assignment.IsText)
            {
                File.WriteAllText(target, Cp1256.GetString(assignment.Chain.Payload), new UTF8Encoding(false));
            }
            else
            {
                File.WriteAllBytes(target, assignment.Chain.Payload);
            }
        }

        var summary = new
        {
            library = label,
            path = libraryPath,
            size = librarySize,
            sha256 = librarySha,
            entries = assignments.Count,
            textObjects = assignments.Count(a => a.IsText),
            binaryObjects = assignments.Count(a => !a.IsText),
            ambiguous = assignments.Count(a => a.Ambiguous),
            payloadBytes = assignments.Sum(a => (long)a.Chain.Bytes),
            extractedAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
        };

        File.WriteAllText(
            Path.Combine(outputDirectory, "inventory.json"),
            JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }),
            new UTF8Encoding(false));
    }

    private static string Csv(string value) =>
        value.Contains(',') || value.Contains('"')
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
}
