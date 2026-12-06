using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads a team's YAML file with YamlDotNet's representation model (no reflection serializer: Native AOT safe), within
/// bounds fit for a configuration file: strict UTF-8, the first document only (what follows it is never read), at most
/// <see cref="MostCharacters"/> characters read and <see cref="MostNesting"/> nested collections. Anything refused is an
/// <see cref="IOException"/>. Its scalars are typed as YAML 1.2's core schema types them (<see cref="Boolean"/>,
/// <see cref="Integer"/>, <see cref="IsText"/>).
/// </summary>
internal static class TeamYaml
{
    /// <summary>The characters read at most: far beyond any team configuration.</summary>
    internal const int MostCharacters = 1024 * 1024;

    /// <summary>The nested collections read at most.</summary>
    internal const int MostNesting = 64;

    private const string CoreTag = "tag:yaml.org,2002:";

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
        Scalar(node, "bool") is { } value
            ? value switch
            {
                "true" or "True" or "TRUE" => true,
                "false" or "False" or "FALSE" => false,
                _ => null,
            }
            : null;

    /// <summary>A whole number within a long: decimal, <c>0o</c> octal or <c>0x</c> hexadecimal, plain or tagged <c>!!int</c>.</summary>
    public static long? Integer(this YamlNode? node)
    {
        if (Scalar(node, "int") is not { } value)
        {
            return null;
        }

        try
        {
            return value switch
            {
                ['0', 'x', .. var hex] when hex.Length > 0 && hex.All(char.IsAsciiHexDigit) => checked((long)ulong.Parse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)),
                ['0', 'o', .. var octal] when octal.Length > 0 && octal.All(digit => char.IsBetween(digit, '0', '7')) => Convert.ToInt64(octal, 8),
                _ => long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number : null,
            };
        }
        catch (Exception tooLarge) when (tooLarge is OverflowException)
        {
            return null;
        }
    }

    /// <summary>A string: a quoted scalar, one tagged <c>!!str</c> or <c>!</c>, or a plain one no other core type reads.</summary>
    public static bool IsText(this YamlNode? node) => node is YamlScalarNode scalar && (scalar.Tag.IsEmpty
        ? scalar.Style is not ScalarStyle.Plain || !(Null(scalar.Value) || Boolean(node) is not null || Integer(node) is not null || Float(scalar.Value))
        : scalar.Tag.Value is "!" or CoreTag + "str");

    /// <summary>The text of a scalar as written (<c>7.50</c> stays <c>7.50</c>); <see langword="null"/> for a null, a collection or a missing node.</summary>
    public static string? ScalarText(this YamlNode? node) =>
        node is YamlScalarNode scalar && !(scalar.Tag.IsEmpty && scalar.Style == ScalarStyle.Plain && Null(scalar.Value)) ? scalar.Value : null;

    /// <summary>A null: a plain untagged <c>~</c>, <c>null</c> or nothing, or a scalar tagged <c>!!null</c>.</summary>
    public static bool IsNull(this YamlNode? node) => node is YamlScalarNode scalar
        && (scalar.Tag.IsEmpty ? scalar.Style == ScalarStyle.Plain && Null(scalar.Value) : scalar.Tag.Value == CoreTag + "null");

    /// <summary>The value of a scalar of this core type: plain and untagged, or tagged with it.</summary>
    private static string? Scalar(YamlNode? node, string type) => node is YamlScalarNode scalar
        && (scalar.Tag.IsEmpty ? scalar.Style == ScalarStyle.Plain : scalar.Tag.Value == CoreTag + type)
            ? scalar.Value ?? string.Empty
            : null;

    private static bool Null([NotNullWhen(false)] string? value) => value is null or "" or "~" or "null" or "Null" or "NULL";

    /// <summary>A float of the core schema; called after <see cref="Null"/>, so never with an empty value.</summary>
    private static bool Float(string value) =>
        value is ".inf" or ".Inf" or ".INF" or "+.inf" or "-.inf" or ".nan" or ".NaN" or ".NAN"
        || ((char.IsAsciiDigit(value[^1]) || value[^1] == '.')
            && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _));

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
