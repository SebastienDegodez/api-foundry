using System.Globalization;
using System.Numerics;
using Foundry.Infrastructure.Shared;
using Foundry.Infrastructure.Shared.Yaml;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>The text is no document swagger-parser reads (unreadable YAML, several documents, a limit passed, a tag it does not know).</summary>
internal sealed class DocUnreadableException(string reason) : Exception(reason);

/// <summary>
/// Loads a text as swagger-parser's YAML loader does (<c>DeserializationUtils.readYamlTree</c>: SnakeYAML's
/// <c>SafeConstructor</c> with a resolver that types a plain scalar as a boolean, an integer, a float or null, and never
/// as a timestamp): one document, aliases expanded (a node shared), merge keys flattened (the merged entries first, the
/// own ones overriding), keys as text. The bounds: 3 145 728 code points, collections nested at most 50 deep, at most
/// 10 000 000 nodes once aliases are expanded, depth 2 000, no alias to a collection still being read. The text as
/// Jackson's strict reader sees it (a key written twice) is told by <see cref="LoadedDocs.DuplicateKeys"/>.
/// </summary>
internal sealed class SnakeYamlDocs
{
    private const int CodePointLimit = 3 * 1024 * 1024;
    private const int NestingLimit = 50;
    private const long NodeLimit = 10_000_000;
    private const int DepthLimit = 2000;
    private const string CoreSchema = "tag:yaml.org,2002:";

    private readonly Dictionary<string, (Doc Node, long Size, int Depth, bool Closed)> anchors = [];
    private bool duplicateKeys;
    private int nesting;

    private SnakeYamlDocs()
    {
    }

    /// <summary>The document of the text and whether a mapping writes a key twice; none when the text holds no document.</summary>
    public static LoadedDocs? Load(string content)
    {
        if (content.EnumerateRunes().Count() > CodePointLimit)
        {
            throw new DocUnreadableException("code points");
        }

        try
        {
            var parser = new Parser(new StringReader(content));
            parser.Consume<StreamStart>();
            if (!parser.TryConsume<DocumentStart>(out _))
            {
                return null;
            }

            var loader = new SnakeYamlDocs();
            var (root, _, _) = loader.Read(parser);
            parser.Consume<DocumentEnd>();
            return parser.TryConsume<StreamEnd>(out _)
                ? new LoadedDocs(root, loader.duplicateKeys)
                : throw new DocUnreadableException("several documents");
        }
        catch (YamlException unreadable)
        {
            throw new DocUnreadableException(unreadable.Message);
        }
    }

    private (Doc Node, long Size, int Depth) Read(IParser parser)
    {
        switch (parser.Current)
        {
            case AnchorAlias alias:
                parser.MoveNext();
                if (!anchors.TryGetValue(alias.Value.Value, out var known) || !known.Closed)
                {
                    throw new DocUnreadableException("alias");
                }

                return (known.Node, known.Size, known.Depth);
            case Scalar scalar:
                parser.MoveNext();
                var made = Scalar(scalar);
                Remember(scalar.Anchor, made, 1, 1);
                return (made, 1, 1);
            case MappingStart:
                return Mapping(parser);
            case SequenceStart:
                return Sequence(parser);
            default:
                throw new DocUnreadableException("event");
        }
    }

    private (Doc Node, long Size, int Depth) Sequence(IParser parser)
    {
        var start = parser.Consume<SequenceStart>();
        Enter();
        var node = Doc.NewArray();
        Open(start.Anchor, node);
        long size = 1;
        var depth = 0;
        while (!parser.TryConsume<SequenceEnd>(out _))
        {
            var (item, itemSize, itemDepth) = Read(parser);
            node.Add(item);
            size = Bounded(size + itemSize);
            depth = Math.Max(depth, itemDepth);
        }

        nesting--;
        Close(start.Anchor, node, size, depth + 1);
        return (node, size, depth + 1);
    }

    private (Doc Node, long Size, int Depth) Mapping(IParser parser)
    {
        var start = parser.Consume<MappingStart>();
        Enter();
        var node = Doc.NewObject();
        Open(start.Anchor, node);
        long size = 1;
        var depth = 0;
        var merged = new List<KeyValuePair<string, Doc>>();
        var own = new List<KeyValuePair<string, Doc>>();
        var written = new HashSet<string>(StringComparer.Ordinal);
        while (!parser.TryConsume<MappingEnd>(out _))
        {
            var keyEvent = parser.Current;
            var (key, keySize, keyDepth) = Read(parser);
            var (value, valueSize, valueDepth) = Read(parser);
            size = Bounded(size + keySize + valueSize);
            depth = Math.Max(depth, Math.Max(keyDepth, valueDepth));
            if (key.Kind is DocKind.Array or DocKind.Object)
            {
                throw new DocUnreadableException("collection key");
            }

            var rawKey = keyEvent is Scalar rawScalar ? rawScalar.Value : key.ScalarText();
            duplicateKeys |= !written.Add(rawKey);
            if (keyEvent is Scalar { Style: ScalarStyle.Plain, Tag.IsEmpty: true } merge && merge.Value == "<<")
            {
                Merge(value, merged);
            }
            else
            {
                own.Add(KeyValuePair.Create(KeyText(key), value));
            }
        }

        foreach (var entry in merged.Concat(own))
        {
            node.Set(entry.Key, entry.Value);
        }

        nesting--;
        Close(start.Anchor, node, size, depth + 1);
        return (node, size, depth + 1);
    }

    /// <summary><c>SafeConstructor.flattenMapping</c>: a mapping, or a sequence of mappings the later of which come first.</summary>
    private static void Merge(Doc value, List<KeyValuePair<string, Doc>> merged)
    {
        if (value.IsObject)
        {
            merged.AddRange(value.Fields);
            return;
        }

        if (!value.IsArray || value.Items.Any(item => !item.IsObject))
        {
            throw new DocUnreadableException("merge");
        }

        foreach (var item in value.Items.Reverse())
        {
            merged.AddRange(item.Fields);
        }
    }

    private static string KeyText(Doc key) => key.Kind == DocKind.Null ? throw new DocUnreadableException("null key") : key.ScalarText();

    private void Enter()
    {
        nesting++;
        if (nesting > NestingLimit)
        {
            throw new DocUnreadableException("nesting");
        }
    }

    private static long Bounded(long size) => size > NodeLimit ? throw new DocUnreadableException("references") : size;

    private void Open(AnchorName anchor, Doc node)
    {
        if (!anchor.IsEmpty)
        {
            anchors[anchor.Value] = (node, 0, 0, false);
        }
    }

    private void Close(AnchorName anchor, Doc node, long size, int depth)
    {
        if (depth > DepthLimit)
        {
            throw new DocUnreadableException("depth");
        }

        Remember(anchor, node, size, depth);
    }

    private void Remember(AnchorName anchor, Doc node, long size, int depth)
    {
        if (!anchor.IsEmpty)
        {
            anchors[anchor.Value] = (node, size, depth, true);
        }
    }

    private static Doc Scalar(Scalar scalar)
    {
        var tag = scalar.Tag.IsEmpty ? null : scalar.Tag.Value;
        if (tag is null || tag == "!")
        {
            return Implicit(scalar.Value, (scalar.Style == ScalarStyle.Plain && tag is null) || tag == "!");
        }

        if (!tag.StartsWith(CoreSchema, StringComparison.Ordinal))
        {
            throw new DocUnreadableException("tag");
        }

        var value = scalar.Value;
        return tag[CoreSchema.Length..] switch
        {
            "str" => Doc.Text(value),
            "int" => Integer(value),
            "float" => Float(value),
            "bool" => JacksonYamlScalars.Boolean(value) is { } truth ? Doc.Boolean(truth) : Doc.Null,
            "null" => Doc.Null,
            "binary" => Doc.Text(Binary(value)),
            _ => throw new DocUnreadableException("tag"),
        };
    }

    private static Doc Implicit(string value, bool plain) => JacksonYamlScalars.Resolve(value, plain) switch
    {
        JacksonYamlScalars.Resolved.Bool => JacksonYamlScalars.Boolean(value) is { } truth ? Doc.Boolean(truth) : Doc.Text(value),
        JacksonYamlScalars.Resolved.Int => Integer(value),
        JacksonYamlScalars.Resolved.Float => Float(value),
        JacksonYamlScalars.Resolved.Null => Doc.Null,
        _ => Doc.Text(value),
    };

    private static string Binary(string value)
    {
        try
        {
            return Convert.ToBase64String(Convert.FromBase64String(string.Concat(value.Where(character => !char.IsWhiteSpace(character)))));
        }
        catch (FormatException unreadable)
        {
            throw new DocUnreadableException(unreadable.Message);
        }
    }

    /// <summary><c>SafeConstructor.ConstructYamlInt</c>: underscores dropped, a sign, then binary, hexadecimal, octal, sexagesimal or decimal.</summary>
    private static Doc Integer(string text)
    {
        var value = text.Replace("_", string.Empty, StringComparison.Ordinal);
        if (value.Length == 0)
        {
            throw new DocUnreadableException("int");
        }

        var sign = 1;
        if (value[0] == '-')
        {
            sign = -1;
            value = value[1..];
        }
        else if (value[0] == '+')
        {
            value = value[1..];
        }

        if (value == "0")
        {
            return Doc.Integer(BigInteger.Zero);
        }

        BigInteger number;
        if (value.StartsWith("0b", StringComparison.Ordinal))
        {
            number = Radix(value[2..], 2);
        }
        else if (value.StartsWith("0x", StringComparison.Ordinal))
        {
            number = Radix(value[2..], 16);
        }
        else if (value.StartsWith('0'))
        {
            number = Radix(value[1..], 8);
        }
        else if (value.Contains(':', StringComparison.Ordinal))
        {
            number = BigInteger.Zero;
            BigInteger base60 = 1;
            foreach (var digits in value.Split(':').Reverse())
            {
                number += Radix(digits, 10) * base60;
                base60 *= 60;
            }
        }
        else
        {
            number = Radix(value, 10);
        }

        return Doc.Integer(sign * number);
    }

    private static BigInteger Radix(string digits, int radix)
    {
        if (digits.Length == 0)
        {
            throw new DocUnreadableException("int");
        }

        var result = BigInteger.Zero;
        foreach (var digit in digits)
        {
            var value = digit switch
            {
                >= '0' and <= '9' => digit - '0',
                >= 'a' and <= 'f' => digit - 'a' + 10,
                >= 'A' and <= 'F' => digit - 'A' + 10,
                _ => 99,
            };
            if (value >= radix)
            {
                throw new DocUnreadableException("int");
            }

            result = (result * radix) + value;
        }

        return result;
    }

    /// <summary><c>SafeConstructor.ConstructYamlFloat</c>.</summary>
    private static Doc Float(string text)
    {
        var value = text.Replace("_", string.Empty, StringComparison.Ordinal);
        var sign = 1.0;
        if (value.StartsWith('-'))
        {
            sign = -1;
            value = value[1..];
        }
        else if (value.StartsWith('+'))
        {
            value = value[1..];
        }

        if (value.Equals(".inf", StringComparison.OrdinalIgnoreCase))
        {
            return Doc.Float(sign * double.PositiveInfinity);
        }

        if (value.Equals(".nan", StringComparison.OrdinalIgnoreCase))
        {
            return Doc.Float(double.NaN);
        }

        if (value.Contains(':', StringComparison.Ordinal))
        {
            var total = 0.0;
            var base60 = 1.0;
            foreach (var digits in value.Split(':').Reverse())
            {
                total += (JavaNumbers.ParseDouble(digits) ?? throw new DocUnreadableException("float")) * base60;
                base60 *= 60;
            }

            return Doc.Float(sign * total);
        }

        return Doc.Float(sign * (JavaNumbers.ParseDouble(value) ?? throw new DocUnreadableException("float")));
    }
}

/// <summary>A loaded document, and whether Jackson's strict reader would have refused it for a key written twice.</summary>
internal sealed record LoadedDocs(Doc Root, bool DuplicateKeys);
