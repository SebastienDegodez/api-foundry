using System.Globalization;
using System.Text;

namespace Foundry.Infrastructure.ApiExamples;

/// <summary>
/// The part of SnakeYAML's <c>Emitter</c> that Jackson's YAML generator drives for a document of mappings, sequences and
/// scalars (default <c>DumperOptions</c>: block style, indent 2, indicator indent 0, width 80, lines split, unicode allowed,
/// <c>maxSimpleKeyLength</c> 128): the same indicators, the same indentation, the same choice among the plain, single quoted,
/// double quoted and literal styles, the same folding of long lines. Ported from the emitter, not from a YAML specification,
/// so that the same examples give the same bytes as the Java writer (§11 Reproductibilité).
/// </summary>
internal sealed class YamlEmitter
{
    private const int BestIndent = 2;
    private const int BestWidth = 80;
    private const int MaxSimpleKeyLength = 128;
    private const string LineBreaks = "\n\u0085\u2028\u2029";

    private readonly StringBuilder stream = new();
    private readonly Stack<int?> indents = new();
    private int column;
    private bool whitespace = true;
    private bool indention = true;
    private int? indent;
    private bool mappingContext;
    private bool simpleKeyContext;
    private int flowLevel;

    private YamlEmitter()
    {
    }

    /// <summary>The document of this root node, as one implicit YAML document (no <c>---</c>).</summary>
    public static string Emit(EmittedNode root)
    {
        var emitter = new YamlEmitter();
        emitter.Node(root, mapping: false, simpleKey: false);
        emitter.WriteIndent();

        return emitter.stream.ToString();
    }

    private void Node(EmittedNode node, bool mapping, bool simpleKey)
    {
        mappingContext = mapping;
        simpleKeyContext = simpleKey;
        switch (node)
        {
            case EmittedScalar scalar:
                IncreaseIndent(flow: true, indentless: false);
                ProcessScalar(scalar);
                indent = indents.Pop();
                break;
            case EmittedSequence sequence:
                if (flowLevel != 0 || sequence.Items.Count == 0)
                {
                    FlowCollection(open: "[", close: "]");
                }
                else
                {
                    BlockSequence(sequence);
                }

                break;
            case EmittedMapping map:
                if (flowLevel != 0 || map.Members.Count == 0)
                {
                    FlowCollection(open: "{", close: "}");
                }
                else
                {
                    BlockMapping(map);
                }

                break;
            default:
                throw new ArgumentException("Not a node", nameof(node));
        }
    }

    /// <summary>An empty collection: <c>[]</c> or <c>{}</c>, as the emitter writes it even in block style.</summary>
    private void FlowCollection(string open, string close)
    {
        WriteIndicator(open, needWhitespace: true, whitespaceAfter: true, indentation: false);
        flowLevel++;
        IncreaseIndent(flow: true, indentless: false);
        indent = indents.Pop();
        flowLevel--;
        WriteIndicator(close, needWhitespace: false, whitespaceAfter: false, indentation: false);
    }

    private void BlockSequence(EmittedSequence sequence)
    {
        IncreaseIndent(flow: false, indentless: mappingContext && !indention);
        foreach (var item in sequence.Items)
        {
            WriteIndent();
            WriteIndicator("-", needWhitespace: true, whitespaceAfter: false, indentation: true);
            Node(item, mapping: false, simpleKey: false);
        }

        indent = indents.Pop();
    }

    private void BlockMapping(EmittedMapping map)
    {
        IncreaseIndent(flow: false, indentless: false);
        foreach (var (name, value) in map.Members)
        {
            WriteIndent();
            var key = new EmittedScalar(name, NameStyle(name));
            if (SimpleKey(key))
            {
                Node(key, mapping: true, simpleKey: true);
                WriteIndicator(":", needWhitespace: false, whitespaceAfter: false, indentation: false);
            }
            else
            {
                WriteIndicator("?", needWhitespace: true, whitespaceAfter: false, indentation: true);
                Node(key, mapping: true, simpleKey: false);
                WriteIndent();
                WriteIndicator(":", needWhitespace: true, whitespaceAfter: false, indentation: true);
            }

            Node(value, mapping: true, simpleKey: false);
        }

        indent = indents.Pop();
    }

    /// <summary>Jackson's <c>needToQuoteName</c>: double quotes, or none.</summary>
    private static ScalarStyle NameStyle(string name) => JacksonQuoting.NeedsQuotesAsName(name) ? ScalarStyle.DoubleQuoted : ScalarStyle.Plain;

    /// <summary><c>checkSimpleKey</c>: a short scalar on one line, not empty.</summary>
    private static bool SimpleKey(EmittedScalar key)
    {
        var analysis = Analyze(key.Text);
        return key.Text.Length < MaxSimpleKeyLength && !analysis.Empty && !analysis.Multiline;
    }

    private void IncreaseIndent(bool flow, bool indentless)
    {
        indents.Push(indent);
        if (indent is null)
        {
            indent = flow ? BestIndent : 0;
        }
        else if (!indentless)
        {
            indent += BestIndent;
        }
    }

    private void WriteIndicator(string indicator, bool needWhitespace, bool whitespaceAfter, bool indentation)
    {
        if (!whitespace && needWhitespace)
        {
            column++;
            stream.Append(' ');
        }

        whitespace = whitespaceAfter;
        indention = indention && indentation;
        column += indicator.Length;
        stream.Append(indicator);
    }

    private void WriteIndent()
    {
        var current = indent ?? 0;
        if (!indention || column > current || (column == current && !whitespace))
        {
            WriteLineBreak();
        }

        WriteWhitespace(current - column);
    }

    private void WriteWhitespace(int length)
    {
        if (length <= 0)
        {
            return;
        }

        whitespace = true;
        column += length;
        stream.Append(' ', length);
    }

    private void WriteLineBreak(char? data = null)
    {
        whitespace = true;
        indention = true;
        column = 0;
        stream.Append(data ?? '\n');
    }

    private void Write(string text, int start, int length)
    {
        column += length;
        stream.Append(text, start, length);
    }

    private void ProcessScalar(EmittedScalar scalar)
    {
        var analysis = Analyze(scalar.Text);
        var style = Choose(scalar.Style, analysis);
        var split = !simpleKeyContext;
        switch (style)
        {
            case Written.DoubleQuoted:
                WriteDoubleQuoted(scalar.Text, split);
                break;
            case Written.SingleQuoted:
                WriteSingleQuoted(scalar.Text, split);
                break;
            case Written.Literal:
                WriteLiteral(scalar.Text);
                break;
            default:
                WritePlain(scalar.Text, split);
                break;
        }
    }

    private Written Choose(ScalarStyle requested, ScalarAnalysis analysis)
    {
        if (requested == ScalarStyle.DoubleQuoted)
        {
            return Written.DoubleQuoted;
        }

        if (requested == ScalarStyle.Plain && PlainAllowed(analysis))
        {
            return Written.Plain;
        }

        if (requested == ScalarStyle.Literal && flowLevel == 0 && !simpleKeyContext && analysis.AllowBlock)
        {
            return Written.Literal;
        }

        return requested == ScalarStyle.Plain && analysis.AllowSingleQuoted && !(simpleKeyContext && analysis.Multiline)
            ? Written.SingleQuoted
            : Written.DoubleQuoted;
    }

    private bool PlainAllowed(ScalarAnalysis analysis) =>
        !(simpleKeyContext && (analysis.Empty || analysis.Multiline))
        && ((flowLevel != 0 && analysis.AllowFlowPlain) || (flowLevel == 0 && analysis.AllowBlockPlain));

    private static ScalarAnalysis Analyze(string scalar)
    {
        if (scalar.Length == 0)
        {
            return new ScalarAnalysis(Empty: true, Multiline: false, AllowFlowPlain: false, AllowBlockPlain: true, AllowSingleQuoted: true, AllowBlock: false);
        }

        var facts = new ScalarFacts { LeadingZero = HasLeadingZero(scalar) };
        if (scalar.StartsWith("---", StringComparison.Ordinal) || scalar.StartsWith("...", StringComparison.Ordinal))
        {
            facts.BlockIndicators = true;
            facts.FlowIndicators = true;
        }

        var preceededByWhitespace = true;
        var followedByWhitespace = scalar.Length == 1 || Blank(CodePointAt(scalar, 1)) || IsLineBreak(CodePointAt(scalar, 1)) || CodePointAt(scalar, 1) == '\r';
        var previousSpace = false;
        var previousBreak = false;
        var index = 0;
        while (index < scalar.Length)
        {
            var c = CodePointAt(scalar, index);
            Indicators(facts, c, index, preceededByWhitespace, followedByWhitespace);
            var isLineBreak = IsLineBreak(c);
            facts.LineBreaks |= isLineBreak;
            facts.SpecialCharacters |= Special(c);
            Whitespace(facts, c, index, scalar.Length, isLineBreak, ref previousSpace, ref previousBreak);
            index += c >= 0x10000 ? 2 : 1;
            preceededByWhitespace = Blank(c) || isLineBreak;
            followedByWhitespace = true;
            if (index + 1 < scalar.Length)
            {
                var beyond = index + (CodePointAt(scalar, index) >= 0x10000 ? 2 : 1);
                followedByWhitespace = beyond >= scalar.Length || Blank(CodePointAt(scalar, beyond)) || isLineBreak;
            }
        }

        return facts.Decide();
    }

    private static void Indicators(ScalarFacts facts, int c, int index, bool preceededByWhitespace, bool followedByWhitespace)
    {
        if (index == 0)
        {
            if (c < 0x80 && "#,[]{}&*!|>'\"%@`".Contains((char)c, StringComparison.Ordinal))
            {
                facts.FlowIndicators = true;
                facts.BlockIndicators = true;
            }

            if (c is '?' or ':')
            {
                facts.FlowIndicators = true;
                facts.BlockIndicators |= followedByWhitespace;
            }

            if (c == '-' && followedByWhitespace)
            {
                facts.FlowIndicators = true;
                facts.BlockIndicators = true;
            }

            return;
        }

        if (c is ',' or '?' or '[' or ']' or '{' or '}')
        {
            facts.FlowIndicators = true;
        }

        if (c == ':')
        {
            facts.FlowIndicators = true;
            facts.BlockIndicators |= followedByWhitespace;
        }

        if (c == '#' && preceededByWhitespace)
        {
            facts.FlowIndicators = true;
            facts.BlockIndicators = true;
        }
    }

    /// <summary>A character other than a line feed or printable ASCII that unicode output does not allow.</summary>
    private static bool Special(int c) =>
        !(c == '\n' || (c >= 0x20 && c <= 0x7E))
        && !(c == 0x85 || (c >= 0xA0 && c <= 0xD7FF) || (c >= 0xE000 && c <= 0xFFFD) || (c >= 0x10000 && c <= 0x10FFFF));

    private static void Whitespace(ScalarFacts facts, int c, int index, int length, bool isLineBreak, ref bool previousSpace, ref bool previousBreak)
    {
        if (c == ' ')
        {
            facts.LeadingSpace |= index == 0;
            facts.TrailingSpace |= index == length - 1;
            facts.BreakSpace |= previousBreak;
            previousSpace = true;
            previousBreak = false;
            return;
        }

        if (isLineBreak)
        {
            facts.LeadingBreak |= index == 0;
            facts.TrailingBreak |= index == length - 1;
            facts.SpaceBreak |= previousSpace;
            previousSpace = false;
            previousBreak = true;
            return;
        }

        previousSpace = false;
        previousBreak = false;
    }

    /// <summary>A null, a space or a tab (<c>Constant.NULL_BL_T</c>).</summary>
    private static bool Blank(int c) => c is 0 or ' ' or '\t';

    private static bool IsLineBreak(int c) => c < 0x10000 && LineBreaks.Contains((char)c, StringComparison.Ordinal);

    /// <summary>A zero followed by digits and underscores only: a number written with a leading zero, which a reader may take for octal.</summary>
    private static bool HasLeadingZero(string scalar) =>
        scalar.Length > 1 && scalar[0] == '0' && scalar.Skip(1).All(character => character is >= '0' and <= '9' or '_');

    private static int CodePointAt(string text, int index) =>
        char.IsHighSurrogate(text[index]) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1])
            ? char.ConvertToUtf32(text[index], text[index + 1])
            : text[index];

    private void WritePlain(string text, bool split)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (!whitespace)
        {
            column++;
            stream.Append(' ');
        }

        whitespace = false;
        indention = false;
        var spaces = false;
        var breaks = false;
        var start = 0;
        var end = 0;
        while (end <= text.Length)
        {
            var ch = end < text.Length ? text[end] : '\0';
            if (spaces)
            {
                if (ch != ' ')
                {
                    if (start + 1 == end && column > BestWidth && split)
                    {
                        WriteIndent();
                        whitespace = false;
                        indention = false;
                    }
                    else
                    {
                        Write(text, start, end - start);
                    }

                    start = end;
                }
            }
            else if (breaks)
            {
                if (!LineBreaks.Contains(ch, StringComparison.Ordinal) || ch == '\0')
                {
                    WriteBreaks(text, start, end);
                    start = end;
                }
            }
            else if (ch == '\0' || LineBreaks.Contains(ch, StringComparison.Ordinal) || ch == ' ')
            {
                Write(text, start, end - start);
                start = end;
            }

            if (ch != '\0')
            {
                spaces = ch == ' ';
                breaks = LineBreaks.Contains(ch, StringComparison.Ordinal);
            }

            end++;
        }
    }

    /// <summary>The breaks of text[start..end), then the indentation of the next line.</summary>
    private void WriteBreaks(string text, int start, int end)
    {
        if (text[start] == '\n')
        {
            WriteLineBreak();
        }

        foreach (var br in text.AsSpan(start, end - start))
        {
            WriteLineBreak(br == '\n' ? null : br);
        }

        WriteIndent();
        whitespace = false;
        indention = false;
    }

    private void WriteSingleQuoted(string text, bool split)
    {
        WriteIndicator("'", needWhitespace: true, whitespaceAfter: false, indentation: false);
        var spaces = false;
        var breaks = false;
        var start = 0;
        var end = 0;
        while (end <= text.Length)
        {
            var ch = end < text.Length ? text[end] : '\0';
            if (spaces)
            {
                if (ch == '\0' || ch != ' ')
                {
                    if (start + 1 == end && column > BestWidth && split && start != 0 && end != text.Length)
                    {
                        WriteIndent();
                    }
                    else
                    {
                        Write(text, start, end - start);
                    }

                    start = end;
                }
            }
            else if (breaks)
            {
                if (ch == '\0' || !LineBreaks.Contains(ch, StringComparison.Ordinal))
                {
                    if (text[start] == '\n')
                    {
                        WriteLineBreak();
                    }

                    foreach (var br in text.AsSpan(start, end - start))
                    {
                        WriteLineBreak(br == '\n' ? null : br);
                    }

                    WriteIndent();
                    start = end;
                }
            }
            else if ((ch == '\0' || LineBreaks.Contains(ch, StringComparison.Ordinal) || ch is ' ' or '\'') && start < end)
            {
                Write(text, start, end - start);
                start = end;
            }

            if (ch == '\'')
            {
                column += 2;
                stream.Append("''");
                start = end + 1;
            }

            if (ch != '\0')
            {
                spaces = ch == ' ';
                breaks = LineBreaks.Contains(ch, StringComparison.Ordinal);
            }

            end++;
        }

        WriteIndicator("'", needWhitespace: false, whitespaceAfter: false, indentation: false);
    }

    private void WriteDoubleQuoted(string text, bool split)
    {
        WriteIndicator("\"", needWhitespace: true, whitespaceAfter: false, indentation: false);
        var start = 0;
        var end = 0;
        while (end <= text.Length)
        {
            char? ch = end < text.Length ? text[end] : null;
            if (ch is null || "\"\\\u0085\u2028\u2029\uFEFF".Contains(ch.Value, StringComparison.Ordinal) || !(ch >= ' ' && ch <= '~'))
            {
                if (start < end)
                {
                    Write(text, start, end - start);
                    start = end;
                }

                if (ch is { } escaped)
                {
                    var data = Escaped(text, escaped, ref end);
                    column += data.Length;
                    stream.Append(data);
                    start = end + 1;
                }
            }

            if (0 < end && end < text.Length - 1 && (ch == ' ' || start >= end) && column + (end - start) > BestWidth && split)
            {
                Fold(text, ref start, end);
            }

            end++;
        }

        WriteIndicator("\"", needWhitespace: false, whitespaceAfter: false, indentation: false);
    }

    private void Fold(string text, ref int start, int end)
    {
        var data = start >= end ? "\\" : string.Concat(text.AsSpan(start, end - start), "\\");
        if (start < end)
        {
            start = end;
        }

        column += data.Length;
        stream.Append(data);
        WriteIndent();
        whitespace = false;
        indention = false;
        if (text[start] == ' ')
        {
            column++;
            stream.Append('\\');
        }
    }

    private static string Escaped(string text, char ch, ref int end)
    {
        if (Replacement(ch) is { } replacement)
        {
            return "\\" + replacement;
        }

        var pair = char.IsHighSurrogate(ch) && end + 1 < text.Length;
        var codePoint = pair ? char.ConvertToUtf32(ch, text[end + 1]) : ch;
        if (Printable(codePoint))
        {
            end += pair ? 1 : 0;
            return char.ConvertFromUtf32(codePoint);
        }

        if (ch <= '\u00FF')
        {
            return "\\x" + ((int)ch).ToString("x2", CultureInfo.InvariantCulture);
        }

        if (pair)
        {
            end++;
            return "\\U" + codePoint.ToString("x8", CultureInfo.InvariantCulture);
        }

        return "\\u" + ((int)ch).ToString("x4", CultureInfo.InvariantCulture);
    }

    private static string? Replacement(char ch) => ch switch
    {
        '\0' => "0",
        '\a' => "a",
        '\b' => "b",
        '\t' => "t",
        '\n' => "n",
        '\v' => "v",
        '\f' => "f",
        '\r' => "r",
        '\u001B' => "e",
        '"' => "\"",
        '\\' => "\\",
        '\u0085' => "N",
        ' ' => "_",
        '\u2028' => "L",
        '\u2029' => "P",
        _ => null,
    };

    /// <summary>SnakeYAML's <c>StreamReader.isPrintable</c> of a code point (a lone surrogate is not).</summary>
    private static bool Printable(int c) =>
        (c >= ' ' && c <= '~') || c is '\t' or '\n' or '\r' or 0x85
        || (c >= 0xA0 && c <= 0xD7FF) || (c >= 0xE000 && c <= 0xFFFD) || (c >= 0x10000 && c <= 0x10FFFF);

    private void WriteLiteral(string text)
    {
        var hints = BlockHints(text);
        WriteIndicator("|" + hints, needWhitespace: true, whitespaceAfter: false, indentation: false);
        WriteLineBreak();
        var breaks = true;
        var start = 0;
        var end = 0;
        while (end <= text.Length)
        {
            var ch = end < text.Length ? text[end] : '\0';
            if (breaks)
            {
                if (ch == '\0' || !LineBreaks.Contains(ch, StringComparison.Ordinal))
                {
                    foreach (var br in text.AsSpan(start, end - start))
                    {
                        WriteLineBreak(br == '\n' ? null : br);
                    }

                    if (ch != '\0')
                    {
                        WriteIndent();
                    }

                    start = end;
                }
            }
            else if (ch == '\0' || LineBreaks.Contains(ch, StringComparison.Ordinal))
            {
                stream.Append(text, start, end - start);
                if (ch == '\0')
                {
                    WriteLineBreak();
                }

                start = end;
            }

            if (ch != '\0')
            {
                breaks = LineBreaks.Contains(ch, StringComparison.Ordinal);
            }

            end++;
        }
    }

    private static string BlockHints(string text)
    {
        var hints = new StringBuilder();
        if (LineBreaks.Contains(text[0], StringComparison.Ordinal) || text[0] == ' ')
        {
            hints.Append(BestIndent.ToString(CultureInfo.InvariantCulture));
        }

        var last = text[^1];
        if (!LineBreaks.Contains(last, StringComparison.Ordinal))
        {
            hints.Append('-');
        }
        else if (text.Length == 1 || LineBreaks.Contains(text[^2], StringComparison.Ordinal))
        {
            hints.Append('+');
        }

        return hints.ToString();
    }

    private enum Written
    {
        Plain,
        SingleQuoted,
        DoubleQuoted,
        Literal,
    }

    private sealed class ScalarFacts
    {
        public bool BlockIndicators { get; set; }

        public bool FlowIndicators { get; set; }

        public bool LineBreaks { get; set; }

        public bool SpecialCharacters { get; set; }

        public bool LeadingSpace { get; set; }

        public bool LeadingBreak { get; set; }

        public bool TrailingSpace { get; set; }

        public bool TrailingBreak { get; set; }

        public bool BreakSpace { get; set; }

        public bool SpaceBreak { get; set; }

        public bool LeadingZero { get; set; }

        public ScalarAnalysis Decide()
        {
            var allowFlowPlain = true;
            var allowBlockPlain = true;
            var allowSingleQuoted = true;
            var allowBlock = true;
            if (LeadingSpace || LeadingBreak || TrailingSpace || TrailingBreak || LeadingZero)
            {
                allowFlowPlain = allowBlockPlain = false;
            }

            if (TrailingSpace)
            {
                allowBlock = false;
            }

            if (BreakSpace)
            {
                allowFlowPlain = allowBlockPlain = allowSingleQuoted = false;
            }

            if (SpaceBreak || SpecialCharacters)
            {
                allowFlowPlain = allowBlockPlain = allowSingleQuoted = allowBlock = false;
            }

            if (LineBreaks)
            {
                allowFlowPlain = false;
            }

            if (FlowIndicators)
            {
                allowFlowPlain = false;
            }

            if (BlockIndicators)
            {
                allowBlockPlain = false;
            }

            return new ScalarAnalysis(Empty: false, Multiline: LineBreaks, allowFlowPlain, allowBlockPlain, allowSingleQuoted, allowBlock);
        }
    }

    private readonly record struct ScalarAnalysis(
        bool Empty,
        bool Multiline,
        bool AllowFlowPlain,
        bool AllowBlockPlain,
        bool AllowSingleQuoted,
        bool AllowBlock);
}
