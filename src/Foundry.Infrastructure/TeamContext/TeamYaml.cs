using System.Text;
using Foundry.Infrastructure.Yaml;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads a team's YAML file with YamlDotNet's representation model (no reflection serializer: Native AOT safe), within
/// bounds fit for a configuration file: strict UTF-8, the first document only (what follows it is never read), at most
/// <see cref="MostCharacters"/> characters read and <see cref="MostNesting"/> nested collections. Anything refused is an
/// <see cref="IOException"/>. Its scalars are typed as YAML 1.2's core schema types them (<see cref="CoreSchemaScalar"/>,
/// shared with <c>YamlDocument</c>: <see cref="Boolean"/>, <see cref="Integer"/>, <see cref="IsText"/>).
/// </summary>
internal static class TeamYaml
{
    /// <summary>The characters read at most: far beyond any team configuration.</summary>
    internal const int MostCharacters = 1024 * 1024;

    /// <summary>The nested collections read at most.</summary>
    internal const int MostNesting = 64;

    /// <summary>
    /// The root of the first document of a file; <see langword="null"/> when it holds none. With
    /// <paramref name="uniqueKeys"/>, a key written twice in one mapping is refused; otherwise its last value is kept.
    /// </summary>
    public static YamlNode? ReadFirstDocument(string file, bool uniqueKeys = false)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true));
            return ReadFirstDocument(reader, uniqueKeys);
        }
        catch (UnauthorizedAccessException denied)
        {
            throw new IOException(denied.Message, denied);
        }
    }

    /// <summary>
    /// The async twin of <see cref="ReadFirstDocument(string, bool)"/>: the same root, the same refusals. The file is read
    /// asynchronously, only up to one character past <see cref="MostCharacters"/> (what the bound counts), then parsed by
    /// the same bounded reader, so that a file the sync read parses is parsed the same way.
    /// </summary>
    public static async Task<YamlNode?> ReadFirstDocumentAsync(string file, CancellationToken cancellationToken, bool uniqueKeys = false)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 4096, useAsync: true);
            using var reader = new StreamReader(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true));
            var fetched = await FetchAsync(reader, cancellationToken);
            return ReadFirstDocument(new StringReader(fetched), uniqueKeys);
        }
        catch (UnauthorizedAccessException denied)
        {
            throw new IOException(denied.Message, denied);
        }
        catch (DecoderFallbackException notUtf8)
        {
            throw new IOException("Not a UTF-8 YAML file", notUtf8);
        }
    }

    /// <summary>The root of the first document of a text; <see langword="null"/> when it holds none.</summary>
    public static YamlNode? ReadFirstDocument(TextReader text, bool uniqueKeys = false)
    {
        try
        {
            var parser = new BoundedParser(new Parser(new BoundedReader(text)));
            parser.Consume<StreamStart>();
            if (!parser.TryConsume<DocumentStart>(out _))
            {
                return null;
            }

            return Node(parser, uniqueKeys);
        }
        catch (Exception notYaml) when (notYaml is YamlException or DecoderFallbackException or InvalidOperationException)
        {
            // Stryker disable once String : exception message, the caller turns it into a refusal with a reason code (Sebastien, 2026-12-06)
            throw new IOException("Not a UTF-8 YAML file", notYaml);
        }
    }

    /// <summary>The text read asynchronously, until it passes the bound by one character (or the file ends).</summary>
    private static async Task<string> FetchAsync(TextReader text, CancellationToken cancellationToken)
    {
        var fetched = new StringBuilder();
        var block = new char[4096];
        int count;
        while (fetched.Length <= MostCharacters && (count = await text.ReadAsync(block.AsMemory(), cancellationToken)) > 0)
        {
            fetched.Append(block, 0, count);
        }

        return fetched.ToString();
    }

    /// <summary>
    /// The node the parser is at, read with what it holds. Aliases are refused (no team file needs them; resolved, they
    /// make cycles and exponential trees), and so is a mapping key that is not a scalar.
    /// </summary>
    private static YamlNode Node(IParser parser, bool uniqueKeys)
    {
        YamlNode node;
        NodeEvent start;
        if (parser.TryConsume<AnchorAlias>(out _))
        {
            // Stryker disable once String : exception message, the caller turns it into a refusal with a reason code (Sebastien, 2026-12-06)
            throw new IOException("A team YAML file uses no alias");
        }
        else if (parser.TryConsume<Scalar>(out var scalar))
        {
            (node, start) = (new YamlScalarNode(scalar.Value) { Style = scalar.Style }, scalar);
        }
        else if (parser.TryConsume<SequenceStart>(out var sequenceStart))
        {
            var sequence = new YamlSequenceNode();
            sequence.Tag = sequenceStart.Tag;
            while (!parser.TryConsume<SequenceEnd>(out _))
            {
                sequence.Add(Node(parser, uniqueKeys));
            }

            return sequence;
        }
        else
        {
            var mappingStart = parser.Consume<MappingStart>();
            var mapping = new YamlMappingNode();
            mapping.Tag = mappingStart.Tag;
            while (!parser.TryConsume<MappingEnd>(out _))
            {
                // Stryker disable once String : exception message, the caller turns it into a refusal with a reason code (Sebastien, 2026-12-06)
                var key = Node(parser, uniqueKeys) as YamlScalarNode ?? throw new IOException("A team YAML file keys its mappings with scalars");
                if (uniqueKeys && mapping.Children.ContainsKey(key))
                {
                    // Stryker disable once String : exception message, the caller turns it into a refusal with a reason code (Sebastien, 2026-12-06)
                    throw new IOException("A key written twice in a team YAML file");
                }

                mapping.Children[key] = Node(parser, uniqueKeys);
            }

            return mapping;
        }

        node.Tag = start.Tag;
        return node;
    }

    /// <summary>The field of a mapping; <see langword="null"/> for anything else.</summary>
    public static YamlNode? Field(this YamlNode? node, string name) =>
        node is YamlMappingNode mapping && mapping.Children.TryGetValue(new YamlScalarNode(name), out var value) ? value : null;

    /// <summary>The items of a sequence, or the values of a mapping; nothing for anything else.</summary>
    public static IEnumerable<YamlNode> Elements(this YamlNode? node) => node switch
    {
        YamlSequenceNode sequence => sequence.Children,
        YamlMappingNode mapping => mapping.Children.Values,
        _ => [],
    };

    /// <summary>A boolean: <c>true</c>, <c>True</c>, <c>TRUE</c> and their <c>false</c> forms, plain or tagged <c>!!bool</c>.</summary>
    public static bool? Boolean(this YamlNode? node) =>
        Typed(node, CoreSchemaType.Boolean) is { } value ? CoreSchemaScalar.Boolean(value) : null;

    /// <summary>A whole number within a long: decimal, <c>0o</c> octal or <c>0x</c> hexadecimal, plain or tagged <c>!!int</c>.</summary>
    public static long? Integer(this YamlNode? node) =>
        Typed(node, CoreSchemaType.Integer) is { } value ? CoreSchemaScalar.Integer(value) : null;

    /// <summary>A string: a quoted scalar, one tagged <c>!!str</c>, <c>!</c> or outside the core schema, or a plain one no other core type reads.</summary>
    public static bool IsText(this YamlNode? node) => Typed(node, CoreSchemaType.String) is not null;

    /// <summary>The text of a scalar as written (<c>7.50</c> stays <c>7.50</c>); <see langword="null"/> for a null, a collection or a missing node.</summary>
    public static string? ScalarText(this YamlNode? node) =>
        node is YamlScalarNode scalar && CoreSchemaScalar.TypeOf(scalar) != CoreSchemaType.Null ? scalar.Value : null;

    /// <summary>A null: a plain untagged <c>~</c>, <c>null</c>, <c>Null</c>, <c>NULL</c> or nothing, or a scalar tagged <c>!!null</c>.</summary>
    public static bool IsNull(this YamlNode? node) => Typed(node, CoreSchemaType.Null) is not null;

    /// <summary>The value of a scalar of this core schema type; <see langword="null"/> for any other node.</summary>
    private static string? Typed(YamlNode? node, CoreSchemaType type) =>
        node is YamlScalarNode scalar && CoreSchemaScalar.TypeOf(scalar) == type ? scalar.Value ?? string.Empty : null;

    /// <summary>The parser, refusing more than <see cref="MostNesting"/> nested collections.</summary>
    private sealed class BoundedParser(IParser parser) : IParser
    {
        private int depth;

        public ParsingEvent? Current => parser.Current;

        public bool MoveNext()
        {
            if (!parser.MoveNext())
            {
                return false;
            }

            if (parser.Current is MappingStart or SequenceStart && ++depth > MostNesting)
            {
                // Stryker disable once String : exception message, the caller turns it into a refusal with a reason code (Sebastien, 2026-12-06)
                throw new IOException($"More than {MostNesting} nested collections in a YAML file");
            }

            if (parser.Current is MappingEnd or SequenceEnd)
            {
                depth--;
            }

            return true;
        }
    }

    /// <summary>The text, refusing to read past <see cref="MostCharacters"/> characters.</summary>
    private sealed class BoundedReader(TextReader text) : TextReader
    {
        private int read;

        public override int Peek() => text.Peek();

        // Stryker disable once all : override TextReader requires; YamlDotNet reads by blocks (Sebastien, 2026-12-06)
        public override int Read() => throw new NotSupportedException("YamlDotNet reads by blocks");

        public override int Read(char[] buffer, int index, int count) => Read(buffer.AsSpan(index, count));

        public override int Read(Span<char> buffer)
        {
            var count = text.Read(buffer);
            return Counted(count, count);
        }

        private int Counted(int characters, int result)
        {
            read += characters;
            // Stryker disable once String : exception message, the caller turns it into a refusal with a reason code (Sebastien, 2026-12-06)
            return read > MostCharacters ? throw new IOException($"A YAML file of more than {MostCharacters} characters") : result;
        }
    }
}
