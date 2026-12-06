using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Foundry.Infrastructure.Shared.Yaml;

/// <summary>
/// Reads a YAML file as Java's <c>new ObjectMapper(new YAMLFactory()).readTree(file)</c> (jackson-dataformat-yaml 2.x over
/// SnakeYAML 2.x) does, from the parser events of YamlDotNet (the event reader <c>YamlTree</c> walks, not a
/// deserializer):
/// <list type="bullet">
/// <item>the bytes decoded as Jackson's lenient <c>UTF8Reader</c> decodes them (an overlong form or a surrogate written in
/// three bytes is read, a bad start or middle byte and a cut sequence are refused), then every code point printable as
/// SnakeYAML's <c>StreamReader</c> requires; both only as far as SnakeYAML reads, by chunks of 1 023 characters;</item>
/// <item>the first document only (nothing for none), what follows it unread;</item>
/// <item>an alias is the text of its anchor's name (Jackson does not resolve aliases), an anchor changes nothing;</item>
/// <item>a key is a scalar's text (a collection or an alias as a key is refused), a key written twice keeps its last
/// value;</item>
/// <item>a scalar typed as <see cref="JacksonYamlScalars"/> says;</item>
/// <item>the bounds: 1 000 nested collections (<c>StreamReadConstraints</c>), 3 145 728 code points in the document
/// (SnakeYAML's <c>codePointLimit</c>, checked before each token).</item>
/// </list>
/// Anything refused is an <see cref="IOException"/>, the <c>IOException</c> Jackson throws.
/// </summary>
internal static class JacksonYaml
{
    private const int MaxDepth = 1000;
    private const int CodePointLimit = 3 * 1024 * 1024;

    /// <summary>The characters SnakeYAML's <c>StreamReader</c> reads at once.</summary>
    internal const int ReadChunk = 1023;

    /// <summary>
    /// The bytes read before parsing a stream: enough for the code point limit and one more chunk, each code point taking
    /// at most four bytes. A document cannot need more: a token that ends past the limit is refused first.
    /// </summary>
    internal const int PrefixBytes = 4 * (CodePointLimit + ReadChunk);

    /// <summary>The tree of the first document of these bytes, the whole stream; <see cref="JacksonNode.Missing"/> when there is none.</summary>
    public static JacksonNode ReadTree(ReadOnlySpan<byte> bytes) => ReadTree(bytes, rest: null);

    /// <summary>
    /// The tree of the first document of a stream, read as SnakeYAML reads it: a bounded prefix (<see cref="PrefixBytes"/>),
    /// whatever the stream's size, its cut not taken for the end of the stream. When the first document needs what lies
    /// past the cut (only blanks and comments can lie between its last token and the cut), the rest is scanned as
    /// <see cref="YamlTail"/> says, as SnakeYAML reads to its next token.
    /// </summary>
    public static JacksonNode ReadTree(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var prefix = new byte[(int)Math.Min(PrefixBytes, Math.Max(0, stream.Length - stream.Position))];
        var read = stream.ReadAtLeast(prefix, prefix.Length, throwOnEndOfStream: false);
        return read < PrefixBytes || stream.Position >= stream.Length
            ? ReadTree(prefix.AsSpan(0, read), rest: null)
            : ReadTree(prefix.AsSpan(0, read), stream);
    }

    /// <summary>The tree of the first document of these bytes, followed by <paramref name="rest"/> when they are a prefix.</summary>
    private static JacksonNode ReadTree(ReadOnlySpan<byte> bytes, Stream? rest)
    {
        var (text, problem, decoded) = Decoded(bytes, whole: rest is null);
        var readable = problem is { } at ? text[..at] : text;
        var (root, furthest, unread) = Compose(readable);
        if (problem is { } unreadable && unreadable < ((furthest / ReadChunk) + 1) * ReadChunk)
        {
            throw new IOException("Not UTF-8 text, or a character YAML does not allow");
        }

        if (rest is null || unread is not { } from)
        {
            return root;
        }

        var next = new YamlTail(text, from, bytes[decoded..], rest).NextToken();
        return next == YamlTail.Next.End || (next == YamlTail.Next.DocumentMarker && root.Kind != JacksonNodeKind.Missing)
            ? root
            : throw new IOException($"The incoming YAML document exceeds the limit: {CodePointLimit} code points.");
    }

    /// <summary>
    /// The first document, how far SnakeYAML read to end it and, when the text ended before its next token, where SnakeYAML
    /// would go on reading (just after its last token).
    /// </summary>
    private static (JacksonNode Root, int Furthest, int? Unread) Compose(string text)
    {
        try
        {
            return new Reading(text).Document();
        }
        catch (Exception notYaml) when (notYaml is YamlException or InvalidOperationException or ArgumentException)
        {
            // YamlDotNet also reports some malformed texts (a tag that is no URI, a cut flow) by these two.
            throw new IOException("Not YAML", notYaml);
        }
    }

    /// <summary>
    /// The characters Jackson's <c>UTF8Reader</c> gives, and the index of the first one it refuses to decode or SnakeYAML
    /// refuses to read (not printable), if any.
    /// </summary>
    /// <remarks>
    /// When the bytes are not <paramref name="whole"/> (a prefix), a sequence they cut is not refused but left undecoded:
    /// the bytes decoded are returned.
    /// </remarks>
    private static (string Text, int? Problem, int Decoded) Decoded(ReadOnlySpan<byte> bytes, bool whole)
    {
        var characters = new System.Text.StringBuilder(bytes.Length);
        var position = 0;
        while (position < bytes.Length)
        {
            if (!whole && Cut(bytes[position..]))
            {
                break;
            }

            if (!Next(bytes, ref position, characters))
            {
                return (characters.ToString(), FirstNotPrintable(characters, characters.Length) ?? characters.Length, position);
            }
        }

        return (characters.ToString(), FirstNotPrintable(characters, characters.Length), position);
    }

    /// <summary>Whether these bytes start with a sequence whose start byte asks for more bytes than they hold.</summary>
    internal static bool Cut(ReadOnlySpan<byte> bytes)
    {
        var first = bytes[0];
        var needed = (first & 0xE0) == 0xC0 ? 1 : (first & 0xF0) == 0xE0 ? 2 : (first & 0xF8) == 0xF0 ? 3 : 0;
        return bytes.Length - 1 < needed;
    }

    /// <summary>One character, or a surrogate pair, decoded as <c>UTF8Reader.read</c> does; false for a refused sequence.</summary>
    internal static bool Next(ReadOnlySpan<byte> bytes, ref int position, System.Text.StringBuilder characters)
    {
        int first = bytes[position++];
        if (first < 0x80)
        {
            characters.Append((char)first);
            return true;
        }

        var (value, needed) = (first & 0xE0) == 0xC0 ? (first & 0x1F, 1)
            : (first & 0xF0) == 0xE0 ? (first & 0x0F, 2)
            : (first & 0xF8) == 0xF0 ? (first & 0x0F, 3)
            : (0, 0);
        if (needed == 0 || bytes.Length - position < needed)
        {
            return false;
        }

        for (var i = 0; i < needed; i++)
        {
            int next = bytes[position++];
            if ((next & 0xC0) != 0x80)
            {
                return false;
            }

            value = (value << 6) | (next & 0x3F);
        }

        if (needed == 3)
        {
            value -= 0x10000;
            characters.Append((char)((0xD800 + (value >> 10)) & 0xFFFF));
            value = 0xDC00 | (value & 0x03FF);
        }

        characters.Append((char)value);
        return true;
    }

    /// <summary>The index of the first code point before <paramref name="end"/> SnakeYAML's <c>StreamReader.isPrintable</c> refuses.</summary>
    internal static int? FirstNotPrintable(System.Text.StringBuilder characters, int end, int from = 0)
    {
        for (var i = from; i < end; i++)
        {
            int codePoint = characters[i];
            if (char.IsHighSurrogate(characters[i]) && i + 1 < end && char.IsLowSurrogate(characters[i + 1]))
            {
                codePoint = char.ConvertToUtf32(characters[i], characters[i + 1]);
            }

            if (!Printable(codePoint))
            {
                return i;
            }

            i += codePoint > 0xFFFF ? 1 : 0;
        }

        return null;
    }

    private static bool Printable(int c) =>
        c is (>= 0x20 and <= 0x7E) or 0x9 or 0xA or 0xD or 0x85 or (>= 0xA0 and <= 0xD7FF) or (>= 0xE000 and <= 0xFFFD)
            or (>= 0x10000 and <= 0x10FFFF);

    /// <summary>One walk of the events of a text: the first document, then how far SnakeYAML had read it.</summary>
    private sealed class Reading(string text)
    {
        // SnakeYAML skips a byte order mark at the start of the stream; YamlDotNet reads it from a text as a character.
        private readonly int skipped = text.StartsWith('\uFEFF') ? 1 : 0;
        private readonly Parser parser = new(new StringReader(text.StartsWith('\uFEFF') ? text[1..] : text));

        /// <summary>The end of the last token read: a scalar, an alias or the end of a flow collection.</summary>
        private int lastTokenEnd;

        public (JacksonNode Root, int Furthest, int? Unread) Document()
        {
            parser.MoveNext();
            parser.MoveNext();
            if (parser.Current is not DocumentStart)
            {
                return (JacksonNode.Missing, text.Length, skipped);
            }

            Advance();
            var root = Read(0);
            var last = parser.Current!;
            if (last is Scalar or AnchorAlias)
            {
                WithinLimit(last);
            }

            var (furthest, ended) = Furthest(last);
            return (root, furthest, ended ? skipped + lastTokenEnd : null);
        }

        /// <summary>The node whose first event is the current one; the current event is its last one after.</summary>
        private JacksonNode Read(int depth)
        {
            switch (parser.Current)
            {
                case Scalar scalar:
                    lastTokenEnd = (int)scalar.End.Index;
                    return JacksonYamlScalars.Decode(scalar);
                case AnchorAlias alias:
                    lastTokenEnd = (int)alias.End.Index;
                    return JacksonNode.Text(alias.Value.Value);
                case MappingStart start:
                    return Mapping(depth + 1, start.Style == MappingStyle.Flow);
                case SequenceStart start:
                    return Sequence(depth + 1, start.Style == SequenceStyle.Flow);
                default:
                    throw new IOException("Unexpected YAML event");
            }
        }

        private JacksonNode Mapping(int depth, bool flow)
        {
            Deep(depth);
            var mapping = JacksonNode.Object();
            Advance();
            while (parser.Current is not MappingEnd)
            {
                var name = parser.Current is Scalar key ? key.Value : throw new IOException("Expected a field name (Scalar value in YAML)");
                Advance();
                mapping.Set(name, Read(depth));
                Advance();
            }

            Ended(flow);
            return mapping;
        }

        private JacksonNode Sequence(int depth, bool flow)
        {
            Deep(depth);
            var sequence = JacksonNode.Array();
            Advance();
            while (parser.Current is not SequenceEnd)
            {
                sequence.Add(Read(depth));
                Advance();
            }

            Ended(flow);
            return sequence;
        }

        /// <summary>A flow collection ends on a token of its own (<c>}</c>, <c>]</c>); a block one on the next token.</summary>
        private void Ended(bool flow)
        {
            if (flow)
            {
                lastTokenEnd = (int)parser.Current!.End.Index;
            }
        }

        private static void Deep(int depth)
        {
            if (depth > MaxDepth)
            {
                throw new IOException($"Document nesting depth exceeds the maximum allowed ({MaxDepth})");
            }
        }

        /// <summary>The next event, after SnakeYAML's check of the document's size before it fetches another token.</summary>
        private void Advance()
        {
            WithinLimit(parser.Current!);
            if (!parser.MoveNext())
            {
                throw new IOException("Unexpected end of YAML");
            }
        }

        /// <summary>
        /// SnakeYAML checks the size before each token it fetches: a token after a node, read from its end. The ends of block
        /// collections come with the token that follows them (one fetch unwinds every indentation), so they start no fetch.
        /// </summary>
        private void WithinLimit(ParsingEvent read)
        {
            if (read is MappingEnd or SequenceEnd)
            {
                return;
            }

            var end = (int)read.End.Index;
            if (end > CodePointLimit && CodePoints(end) > CodePointLimit)
            {
                throw new IOException($"The incoming YAML document exceeds the limit: {CodePointLimit} code points.");
            }
        }

        private int CodePoints(int characters)
        {
            var count = 0;
            for (var i = 0; i < characters && i < text.Length; i++)
            {
                count += char.IsLowSurrogate(text[i]) && i > 0 && char.IsHighSurrogate(text[i - 1]) ? 0 : 1;
            }

            return count;
        }

        /// <summary>
        /// The furthest character SnakeYAML looked at to end the first document: the start of the token that follows it,
        /// and the few characters that tell a document marker; the end of its last node when what follows cannot be read.
        /// And whether the text ended before that token.
        /// </summary>
        private (int Furthest, bool Ended) Furthest(ParsingEvent last)
        {
            try
            {
                return parser.MoveNext() && parser.Current is { } next
                    ? ((int)next.Start.Index + 3, next.Start.Index >= text.Length - skipped)
                    : (text.Length, true);
            }
            catch (YamlException)
            {
                return ((int)last.End.Index, false);
            }
        }
    }
}
