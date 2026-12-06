using Foundry.Application.Shared.ContractAudits;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace Foundry.Infrastructure.ContractCorrection;

/// <summary>A place in a text as SnakeYAML's <c>Mark</c> counts it: the line and the column from 0, and the index of the character.</summary>
internal readonly record struct Place(int Line, int Column, int Index);

/// <summary>A node of the YAML tree the editor patches: it keeps where it starts and ends in the text.</summary>
internal abstract class MarkedNode(Place start, Place end)
{
    public Place Start { get; } = start;

    /// <summary>Where the node ends; a collection learns it once its last entry is read.</summary>
    public Place End { get; internal set; } = end;
}

internal sealed class MarkedScalar(string value, ScalarStyle style, Place start, Place end) : MarkedNode(start, end)
{
    public string Value { get; } = value;

    public ScalarStyle Style { get; } = style;
}

internal sealed class MarkedMapping(bool flow, Place start, Place end) : MarkedNode(start, end)
{
    public bool Flow { get; } = flow;

    public bool Block => !Flow;

    public List<MarkedEntry> Entries { get; } = [];
}

internal sealed class MarkedSequence(bool flow, Place start, Place end) : MarkedNode(start, end)
{
    public bool Flow { get; } = flow;

    public bool Block => !Flow;

    public List<MarkedNode> Items { get; } = [];
}

/// <summary>One key and its value in a mapping, as SnakeYAML's <c>NodeTuple</c>.</summary>
internal sealed record MarkedEntry(MarkedNode Key, MarkedNode Value)
{
    /// <summary>
    /// Whether this entry's value is written after its key: SnakeYAML gives an alias the node of its anchor, which
    /// starts before.
    /// </summary>
    public bool Written => Value.Start.Index >= Key.End.Index;
}

/// <summary>
/// Composes the single YAML document of a text into a tree that keeps the marks of its nodes, as SnakeYAML's
/// <c>compose</c> does: an alias is the very node its anchor named, and the number of aliases of collections is
/// bounded. YAML errors surface as <see cref="YamlException"/>.
/// </summary>
internal sealed class MarkedYamlTree
{
    private const int AliasLimit = 10;

    private readonly Dictionary<string, MarkedNode> anchors = [];
    private int aliases;

    private MarkedYamlTree()
    {
    }

    /// <summary>The root of the document; none when the text holds no document; refused when it holds several.</summary>
    public static MarkedNode? Compose(string content)
    {
        var parser = new Parser(new StringReader(content));
        parser.Consume<StreamStart>();
        if (!parser.TryConsume<DocumentStart>(out _))
        {
            return null;
        }
        var root = new MarkedYamlTree().Read(parser);
        parser.Consume<DocumentEnd>();
        // Thrown directly: the outline reader rejects these texts first, so the editor only meets them from a caller that skipped it.
        return parser.TryConsume<StreamEnd>(out _) ? root : throw new ContractNotReadableException();
    }

    private static Place Of(Mark mark) => new((int)mark.Line - 1, (int)mark.Column - 1, (int)mark.Index);

    /// <summary>
    /// Where a collection ends: a block collection where the next token starts, a flow one after its closing bracket
    /// (YamlDotNet marks the bracket itself, SnakeYAML what follows it).
    /// </summary>
    private static Place Closed(Mark end, bool flow) =>
        flow ? new Place((int)end.Line - 1, (int)end.Column, (int)end.Index + 1) : Of(end);

    private MarkedNode Read(IParser parser) =>
        parser.Current switch
        {
            AnchorAlias => Alias(parser.Consume<AnchorAlias>()),
            Scalar => ReadScalar(parser.Consume<Scalar>()),
            MappingStart => Mapping(parser),
            SequenceStart => Sequence(parser),
            // Thrown directly: the outline reader rejects these texts first (see Compose).
            _ => throw new ContractNotReadableException(),
        };

    private MarkedNode Alias(AnchorAlias alias)
    {
        var node = anchors.GetValueOrDefault(alias.Value.Value) ?? throw new ContractNotReadableException();
        aliases += node is MarkedScalar ? 0 : 1;
        return aliases > AliasLimit ? throw new ContractNotReadableException(ContractNotReadableReason.Aliases) : node;
    }

    private MarkedScalar ReadScalar(Scalar scalar)
    {
        var node = new MarkedScalar(scalar.Value, scalar.Style, Of(scalar.Start), Of(scalar.End));
        Register(scalar, node);
        return node;
    }

    private MarkedMapping Mapping(IParser parser)
    {
        var start = parser.Consume<MappingStart>();
        var mapping = new MarkedMapping(start.Style == MappingStyle.Flow, Of(start.Start), Of(start.End));
        Register(start, mapping);
        while (!parser.Accept<MappingEnd>(out _))
        {
            var key = Read(parser);
            mapping.Entries.Add(new MarkedEntry(key, Read(parser)));
        }
        mapping.End = Closed(parser.Consume<MappingEnd>().End, mapping.Flow);
        return mapping;
    }

    private MarkedSequence Sequence(IParser parser)
    {
        var start = parser.Consume<SequenceStart>();
        var sequence = new MarkedSequence(start.Style == SequenceStyle.Flow, Of(start.Start), Of(start.End));
        Register(start, sequence);
        while (!parser.Accept<SequenceEnd>(out _))
        {
            sequence.Items.Add(Read(parser));
        }
        sequence.End = Closed(parser.Consume<SequenceEnd>().End, sequence.Flow);
        return sequence;
    }

    private void Register(NodeEvent start, MarkedNode node)
    {
        if (!start.Anchor.IsEmpty)
        {
            anchors[start.Anchor.Value] = node;
        }
    }
}
