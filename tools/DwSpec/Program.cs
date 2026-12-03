using System.Globalization;
using System.Text;
using System.Text.Json;

namespace DawatiHub.DwSpec;

/// <summary>
/// Reads exported PowerBuilder 6 DataWindow source (.srd) and writes a normalised JSON
/// description of its print specification: paper, orientation, margins, band heights, the
/// group/newpage rule and every object's geometry and font.
///
/// It is deliberately a structural parser, not an interpreter: it records what the recovered
/// source says and never "fixes" a value. Unknown keys are preserved so nothing is lost.
///
/// Usage: DwSpec &lt;objects-directory&gt; &lt;output.json&gt;
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("usage: DwSpec <objects-directory> <output.json>");
            return 2;
        }

        var directory = Path.GetFullPath(args[0]);
        var output = Path.GetFullPath(args[1]);
        var files = Directory.GetFiles(directory, "*.srd").OrderBy(f => f, StringComparer.Ordinal).ToList();

        if (files.Count == 0)
        {
            Console.Error.WriteLine($"no .srd files in {directory}");
            return 3;
        }

        var documents = new List<object>();
        foreach (var file in files)
        {
            var text = File.ReadAllText(file, Encoding.UTF8);
            var parser = new Parser(text);
            var blocks = parser.ParseDocument();

            if (Environment.GetEnvironmentVariable("DAWATI_DWSPEC_DEBUG") == "1")
            {
                Console.WriteLine($"{Path.GetFileName(file)}: {blocks.Count} top-level blocks");
                foreach (var block in blocks)
                {
                    Console.WriteLine($"  {block.Keyword} attrs={block.Attributes.Count} children={block.Children.Count}");
                }
            }

            documents.Add(Describe(Path.GetFileNameWithoutExtension(file), blocks));
        }

        var payload = new
        {
            source = directory,
            generatedAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            documents
        };

        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(
            output,
            JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }),
            new UTF8Encoding(false));

        Console.WriteLine($"datawindows {files.Count}");
        Console.WriteLine($"output      {output}");
        return 0;
    }

    private static object Describe(string name, List<Block> blocks)
    {
        var dw = blocks.FirstOrDefault(b => b.Keyword == "datawindow");
        var table = blocks.FirstOrDefault(b => b.Keyword == "table");

        var bands = blocks
            .Where(b => b.Keyword is "header" or "detail" or "footer" or "summary" or "header.1" or "footer.1")
            .Select(b => new
            {
                band = b.Keyword,
                height = Number(b, "height"),
                color = b.Attributes.GetValueOrDefault("color")
            })
            .ToList();

        var groups = blocks
            .Where(b => b.Keyword == "group")
            .Select(b => new
            {
                level = Number(b, "level"),
                headerHeight = Number(b, "header.height"),
                trailerHeight = Number(b, "trailer.height"),
                newPage = b.Attributes.GetValueOrDefault("newpage"),
                by = b.Attributes.GetValueOrDefault("by")
            })
            .ToList();

        var objects = blocks
            .Where(b => b.Keyword is "text" or "column" or "compute" or "line" or "rectangle" or "graph" or "button" or "groupbox")
            .Select((b, index) => new
            {
                index,
                type = b.Keyword,
                band = b.Attributes.GetValueOrDefault("band"),
                name = b.Attributes.GetValueOrDefault("name"),
                x = Number(b, "x"),
                y = Number(b, "y"),
                width = Number(b, "width"),
                height = Number(b, "height"),
                alignment = Number(b, "alignment"),
                fontFace = b.Attributes.GetValueOrDefault("font.face"),
                fontHeight = Number(b, "font.height"),
                fontWeight = Number(b, "font.weight"),
                fontCharset = Number(b, "font.charset"),
                format = b.Attributes.GetValueOrDefault("format"),
                text = b.Attributes.GetValueOrDefault("text"),
                expression = b.Attributes.GetValueOrDefault("expression"),
                visible = b.Attributes.GetValueOrDefault("visible"),
                line = b.Keyword == "line"
                    ? new
                    {
                        x1 = Number(b, "x1"),
                        y1 = Number(b, "y1"),
                        x2 = Number(b, "x2"),
                        y2 = Number(b, "y2"),
                        penWidth = Number(b, "pen.width")
                    }
                    : null
            })
            .ToList();

        var columns = table?.Children
            .Where(c => c.Keyword == "column")
            .Select(c => new
            {
                name = c.Attributes.GetValueOrDefault("name"),
                dbname = c.Attributes.GetValueOrDefault("dbname"),
                type = c.Attributes.GetValueOrDefault("type"),
                key = c.Attributes.GetValueOrDefault("key"),
                update = c.Attributes.GetValueOrDefault("update")
            })
            .ToList();

        return new
        {
            name,
            units = Number(dw, "units"),
            orientation = Number(dw, "print.orientation"),
            paperSize = Number(dw, "print.paper.size"),
            paperSource = Number(dw, "print.paper.source"),
            margin = new
            {
                left = Number(dw, "print.margin.left"),
                right = Number(dw, "print.margin.right"),
                top = Number(dw, "print.margin.top"),
                bottom = Number(dw, "print.margin.bottom")
            },
            bands,
            groups,
            columns,
            retrieve = table?.Attributes.GetValueOrDefault("retrieve"),
            objects
        };
    }

    private static int? Number(Block? block, string key)
    {
        if (block is null || !block.Attributes.TryGetValue(key, out var value))
        {
            return null;
        }

        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private sealed record Block(string Keyword, Dictionary<string, string> Attributes, List<Block> Children);

    /// <summary>
    /// Minimal tokenizer for the PowerBuilder DataWindow export syntax. It understands quoted
    /// strings (with <c>~</c> escapes), nested parentheses and <c>name=value</c> pairs.
    /// </summary>
    private sealed class Parser
    {
        private readonly string _text;
        private int _position;

        public Parser(string text) => _text = text;

        public List<Block> ParseDocument()
        {
            var blocks = new List<Block>();
            while (_position < _text.Length)
            {
                var before = _position;
                var block = ParseBlock();
                if (block is not null)
                {
                    blocks.Add(block);
                }

                if (_position == before)
                {
                    _position++;
                }
            }

            return blocks;
        }

        private Block? ParseBlock()
        {
            SkipTrivia();
            if (_position >= _text.Length)
            {
                return null;
            }

            var keyword = ReadIdentifier();
            if (keyword.Length == 0)
            {
                _position++;
                return null;
            }

            SkipTrivia();
            var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var children = new List<Block>();

            if (_position < _text.Length && _text[_position] == '(')
            {
                _position++;
                ParseAttributes(attributes, children);
            }

            return new Block(keyword, attributes, children);
        }

        private void ParseAttributes(Dictionary<string, string> attributes, List<Block> children)
        {
            while (_position < _text.Length)
            {
                SkipTrivia();
                if (_position >= _text.Length)
                {
                    return;
                }

                if (_text[_position] == ')')
                {
                    _position++;
                    return;
                }

                var key = ReadIdentifier();
                if (key.Length == 0)
                {
                    // Nested construct such as `column=(...)` starts with an identifier followed
                    // by '='; anything else is skipped defensively.
                    _position++;
                    continue;
                }

                SkipTrivia();
                if (_position < _text.Length && _text[_position] == '=')
                {
                    _position++;
                    SkipTrivia();

                    if (_position < _text.Length && _text[_position] == '(' && key.Equals("column", StringComparison.OrdinalIgnoreCase))
                    {
                        _position++;
                        var inner = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        var innerChildren = new List<Block>();
                        ParseAttributes(inner, innerChildren);
                        children.Add(new Block(key, inner, innerChildren));
                        continue;
                    }

                    attributes[key] = ReadValue();
                    continue;
                }

                // A bare keyword inside a block (for example `newpage=yes` handled above);
                // treat it as a flag.
                attributes[key] = string.Empty;
            }
        }

        private string ReadValue()
        {
            if (_position >= _text.Length)
            {
                return string.Empty;
            }

            if (_text[_position] == '"')
            {
                _position++;
                var builder = new StringBuilder();
                while (_position < _text.Length)
                {
                    var c = _text[_position];
                    if (c == '~' && _position + 1 < _text.Length)
                    {
                        builder.Append(_text[_position + 1]);
                        _position += 2;
                        continue;
                    }

                    if (c == '"')
                    {
                        _position++;
                        break;
                    }

                    builder.Append(c);
                    _position++;
                }

                return builder.ToString();
            }

            if (_text[_position] == '(')
            {
                // A parenthesised value, for example `type=char(15)` or `by=("a" , "b")`.
                var start = _position;
                var depth = 0;
                while (_position < _text.Length)
                {
                    var c = _text[_position];
                    if (c == '"')
                    {
                        _position++;
                        while (_position < _text.Length)
                        {
                            if (_text[_position] == '~')
                            {
                                _position += 2;
                                continue;
                            }

                            if (_text[_position] == '"')
                            {
                                _position++;
                                break;
                            }

                            _position++;
                        }

                        continue;
                    }

                    if (c == '(')
                    {
                        depth++;
                    }
                    else if (c == ')')
                    {
                        depth--;
                        if (depth == 0)
                        {
                            _position++;
                            break;
                        }
                    }

                    _position++;
                }

                return _text[start.._position];
            }

            var valueStart = _position;
            var builder2 = new StringBuilder();
            while (_position < _text.Length)
            {
                var c = _text[_position];
                if (c is ' ' or '\t' or '\r' or '\n' or ')' or '"')
                {
                    break;
                }

                if (c == '(')
                {
                    // Inline parenthesised suffix such as `char(15)`: consume it as part of the value.
                    var depth = 0;
                    while (_position < _text.Length)
                    {
                        var inner = _text[_position];
                        builder2.Append(inner);
                        _position++;
                        if (inner == '(')
                        {
                            depth++;
                        }
                        else if (inner == ')')
                        {
                            depth--;
                            if (depth == 0)
                            {
                                break;
                            }
                        }
                    }

                    continue;
                }

                builder2.Append(c);
                _position++;
            }

            if (builder2.Length > 0)
            {
                return builder2.ToString();
            }

            return _text[valueStart.._position];
        }

        private string ReadIdentifier()
        {
            var start = _position;
            while (_position < _text.Length)
            {
                var c = _text[_position];
                if (char.IsLetterOrDigit(c) || c is '_' or '.' or '-' or ':' or '$' or '#')
                {
                    _position++;
                    continue;
                }

                break;
            }

            return _text[start.._position];
        }

        private void SkipTrivia()
        {
            while (_position < _text.Length && char.IsWhiteSpace(_text[_position]))
            {
                _position++;
            }
        }
    }
}
