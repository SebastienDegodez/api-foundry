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
    private const int ReadChunk = 1023;

    /// <summary>The tree of the first document; <see cref="JacksonNode.Missing"/> when there is none.</summary>
    public static JacksonNode ReadTree(ReadOnlySpan<byte> bytes)
    {
        var (text, problem) = Decoded(bytes);
        var readable = problem is { } at ? text[..at] : text;
        var (root, furthest) = Compose(readable);
        return problem is { } unreadable && unreadable < ((furthest / ReadChunk) + 1) * ReadChunk
            ? throw new IOException("Not UTF-8 text, or a character YAML does not allow")
            : root;
    }

    private static (JacksonNode Root, int Furthest) Compose(string text)
    {
        try
        {
            var reading = new Reading(text);
            return reading.Document();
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
    private static (string Text, int? Problem) Decoded(ReadOnlySpan<byte> bytes)
    {
        var characters = new System.Text.StringBuilder(bytes.Length);
        var position = 0;
        while (position < bytes.Length)
        {
            if (!Next(bytes, ref position, characters))
            {
                return (characters.ToString(), FirstNotPrintable(characters) ?? characters.Length);
            }
        }

        return (characters.ToString(), FirstNotPrintable(characters));
    }

    /// <summary>One character, or a surrogate pair, decoded as <c>UTF8Reader.read</c> does; false for a refused sequence.</summary>
    private static bool Next(ReadOnlySpan<byte> bytes, ref int position, System.Text.StringBuilder characters)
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

    /// <summary>The index of the first code point SnakeYAML's <c>StreamReader.isPrintable</c> refuses.</summary>
    private static int? FirstNotPrintable(System.Text.StringBuilder characters)
    {
        for (var i = 0; i < characters.Length; i++)
        {
            int codePoint = characters[i];
            if (char.IsHighSurrogate(characters[i]) && i + 1 < characters.Length && char.IsLowSurrogate(characters[i + 1]))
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
        private readonly Parser parser = new(new StringReader(text.StartsWith('\uFEFF') ? text[1..] : text));

        public (JacksonNode Root, int Furthest) Document()
        {
            parser.MoveNext();
            parser.MoveNext();
            if (parser.Current is not DocumentStart)
            {
                return (JacksonNode.Missing, text.Length);
            }

            Advance();
            var root = Read(0);
            var last = parser.Current!;
            if (last is Scalar or AnchorAlias)
            {
                WithinLimit(last);
            }

            return (root, Furthest(last));
        }

        /// <summary>The node whose first event is the current one; the current event is its last one after.</summary>
        private JacksonNode Read(int depth) => parser.Current switch
        {
            Scalar scalar => JacksonYamlScalars.Decode(scalar),
            AnchorAlias alias => JacksonNode.Text(alias.Value.Value),
            MappingStart => Mapping(depth + 1),
            SequenceStart => Sequence(depth + 1),
            _ => throw new IOException("Unexpected YAML event"),
        };

        private JacksonNode Mapping(int depth)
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

            return mapping;
        }

        private JacksonNode Sequence(int depth)
        {
            Deep(depth);
            var sequence = JacksonNode.Array();
            Advance();
            while (parser.Current is not SequenceEnd)
            {
                sequence.Add(Read(depth));
                Advance();
            }

            return sequence;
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
        /// </summary>
        private int Furthest(ParsingEvent last)
        {
            try
            {
                return parser.MoveNext() && parser.Current is { } next ? (int)next.Start.Index + 3 : text.Length;
            }
            catch (YamlException)
            {
                return (int)last.End.Index;
            }
        }
    }
}
