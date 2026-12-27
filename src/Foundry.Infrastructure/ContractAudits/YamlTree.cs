using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractAudits;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>A node of the YAML tree the outline reads: it keeps the line of its start, which a SARIF report points to.</summary>
internal abstract class YamlNode(int line)
{
    public int Line { get; } = line;
}

internal sealed class YamlScalar(string value, int line, bool plain = false) : YamlNode(line)
{
    public string Value { get; } = value;

    /// <summary>Written without quotes: only then does a scalar mean YAML's null (<c>~</c>) or any other resolved type.</summary>
    public bool Plain { get; } = plain;
}

/// <summary>A mapping keeps its entries in document order, a key written twice included: a dictionary would hide it.</summary>
internal sealed class YamlMapping(int line) : YamlNode(line)
{
    private const int SmallEnoughToScan = 16;

    private Dictionary<string, YamlNode>? values;

    public List<KeyValuePair<YamlNode, YamlNode>> Entries { get; } = [];

    /// <summary>The value of the first entry with this scalar key; none without one. Read once the mapping is composed.</summary>
    public YamlNode? Value(string key) => Entries.Count > SmallEnoughToScan
        ? (values ??= Indexed()).GetValueOrDefault(key)
        : Entries.FirstOrDefault(entry => entry.Key is YamlScalar scalar && scalar.Value == key).Value;

    /// <summary>A large mapping (the paths, the schemas) is asked for one key per operation or reference: scanning it each time never ends.</summary>
    private Dictionary<string, YamlNode> Indexed()
    {
        var index = new Dictionary<string, YamlNode>(Entries.Count, StringComparer.Ordinal);
        foreach (var entry in Entries)
        {
            if (entry.Key is YamlScalar scalar)
            {
                index.TryAdd(scalar.Value, entry.Value);
            }
        }
        return index;
    }
}

internal sealed class YamlSequence(int line) : YamlNode(line)
{
    public List<YamlNode> Items { get; } = [];
}

/// <summary>
/// Composes the single YAML document of a text into a <see cref="YamlNode"/> tree (a stream of several documents is refused: "expected a single document in the stream"): an alias is the very node its anchor named (so a
/// recursive anchor makes a loop), and the number of aliases of collections and the depth of the nesting are bounded before anything walks the tree.
/// </summary>
internal sealed class YamlTree
{
    private const int AliasLimit = 10;
    private const int NestingLimit = 50;

    private readonly Dictionary<string, YamlNode> anchors = [];
    private int aliases;

    private YamlTree()
    {
    }

    /// <summary>The root of the document; none when the text holds no document; refused when it holds several. YAML errors surface as <see cref="YamlException"/>.</summary>
    public static YamlNode? Compose(string content)
    {
        var parser = new Parser(new StringReader(content));
        parser.Consume<StreamStart>();
        if (!parser.TryConsume<DocumentStart>(out _))
        {
            return null;
        }
        var root = new YamlTree().Read(parser, 0);
        parser.Consume<DocumentEnd>();
        return parser.TryConsume<StreamEnd>(out _) ? root : throw new ContractNotReadableException();
    }

    private YamlNode Read(IParser parser, int depth)
    {
        if (depth > NestingLimit)
        {
            throw new ContractNotReadableException();
        }
        return parser.Current switch
        {
            AnchorAlias => Alias(parser.Consume<AnchorAlias>()),
            Scalar => Remember(parser.Consume<Scalar>(), scalar => new YamlScalar(scalar.Value, (int)scalar.Start.Line, scalar.Style == ScalarStyle.Plain)),
            MappingStart => Mapping(parser, depth),
            SequenceStart => Sequence(parser, depth),
            _ => throw new ContractNotReadableException(),
        };
    }

    private YamlNode Alias(AnchorAlias alias)
    {
        var node = anchors.GetValueOrDefault(alias.Value.Value) ?? throw new ContractNotReadableException();
        aliases += node is YamlScalar ? 0 : 1;
        return aliases > AliasLimit ? throw new ContractNotReadableException(ContractNotReadableReason.Aliases) : node;
    }

    private YamlMapping Mapping(IParser parser, int depth)
    {
        var start = parser.Consume<MappingStart>();
        var mapping = new YamlMapping((int)start.Start.Line);
        Register(start, mapping);
        while (!parser.TryConsume<MappingEnd>(out _))
        {
            var key = Read(parser, depth + 1);
            mapping.Entries.Add(KeyValuePair.Create(key, Read(parser, depth + 1)));
        }
        return mapping;
    }

    private YamlSequence Sequence(IParser parser, int depth)
    {
        var start = parser.Consume<SequenceStart>();
        var sequence = new YamlSequence((int)start.Start.Line);
        Register(start, sequence);
        while (!parser.TryConsume<SequenceEnd>(out _))
        {
            sequence.Items.Add(Read(parser, depth + 1));
        }
        return sequence;
    }

    private YamlNode Remember(Scalar scalar, Func<Scalar, YamlNode> node)
    {
        var made = node(scalar);
        Register(scalar, made);
        return made;
    }

    private void Register(NodeEvent start, YamlNode node)
    {
        if (!start.Anchor.IsEmpty)
        {
            anchors[start.Anchor.Value] = node;
        }
    }
}
