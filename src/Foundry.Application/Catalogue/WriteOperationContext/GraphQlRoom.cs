using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// What is left of the length an agent reads (<see cref="AgentAnswerCap"/>) for the parts of a GraphQL operation, and the types whose values it already
/// reads: what an enumeration, a union or an interface stands for is given once. A part given whole or not at all closes the room when it does not fit: those after it are named alone.
/// </summary>
internal sealed class GraphQlRoom(Func<Phrase, string> say, int characters)
{
    private readonly HashSet<string> described = new(StringComparer.Ordinal);
    private bool closed;

    /// <summary>The characters left.</summary>
    internal int Left { get; private set; } = characters;

    /// <summary>A room of this size where the types described here are not described again.</summary>
    internal GraphQlRoom After(int size)
    {
        var next = new GraphQlRoom(say, size);
        next.described.UnionWith(described);
        return next;
    }

    /// <summary>Gives no other part whole.</summary>
    internal void Close() => closed = true;

    /// <summary>The length of these lines when nothing of them is left out.</summary>
    internal int LengthOf(GraphQlLines lines) => Block(lines).Length();

    /// <summary>These lines whole; none, nor any after them, when they do not fit.</summary>
    internal OperationContextMarkdown? Whole(GraphQlLines lines) => Kept(lines, Whole(Block(lines)));

    /// <summary>This part; none, nor any after it, when it does not fit.</summary>
    internal OperationContextMarkdown? Whole(OperationContextMarkdown part)
    {
        closed = closed || part.Length() > Left;
        if (closed)
        {
            return null;
        }

        Left -= part.Length();
        return part;
    }

    /// <summary>These lines, whole when they fit <paramref name="most"/> characters, or else shortened; none when even their first field does not fit.</summary>
    internal OperationContextMarkdown? Shortened(GraphQlLines lines, int most)
    {
        var bare = lines.WithoutDescriptions();
        var shortest = bare.WithShortLists();
        if (new[] { lines, bare, shortest }.FirstOrDefault(one => LengthOf(one) <= most) is { } fitting)
        {
            return Taken(fitting);
        }

        var count = MostFields(shortest, most);
        return count == 0 ? null : Taken(shortest.First(count));
    }

    /// <summary>These lines, whatever their length.</summary>
    internal OperationContextMarkdown Taken(GraphQlLines lines)
    {
        var part = Block(lines);
        Left -= part.Length();
        return Kept(lines, part)!;
    }

    /// <summary>How many of the first fields fit.</summary>
    private int MostFields(GraphQlLines lines, int most)
    {
        var (fits, exceeds) = (0, lines.Fields.Count);
        while (exceeds - fits > 1)
        {
            var middle = (fits + exceeds) / 2;
            (fits, exceeds) = LengthOf(lines.First(middle)) <= most ? (middle, exceeds) : (fits, middle);
        }

        return fits;
    }

    private OperationContextMarkdown? Kept(GraphQlLines lines, OperationContextMarkdown? part)
    {
        if (part is not null)
        {
            described.UnionWith(lines.Fields.Where(StandsForSeveral).Select(NameOf));
        }

        return part;
    }

    private OperationContextMarkdown Block(GraphQlLines lines)
    {
        var (part, known) = (new OperationContextMarkdown(say(Phrase.Label("operation.context.contract"))), new HashSet<string>(described, StringComparer.Ordinal));
        IReadOnlyList<Phrase> written = [.. lines.Head, .. lines.Fields.SelectMany(field => lines.Written(field, StandsForSeveral(field) && !known.Add(NameOf(field))))];
        if (written.Count > 0)
        {
            part.Contract(ChannelMarkdown.Lines(say, written));
        }

        foreach (var note in lines.Notes)
        {
            part.Paragraph(say(note));
        }

        if (lines.LeftOut > 0)
        {
            part.Paragraph(say(Phrase.Label("ui.graphql.leftOut", OperationContextWords.Count(lines.LeftOut))));
        }

        return part;
    }

    private static bool StandsForSeveral(GraphQlFieldViewModel field) => field.Values.Count + field.OneOf.Count > 0;

    private static string NameOf(GraphQlFieldViewModel field) => new GraphQlTypeReference(field.Type).Named();
}
