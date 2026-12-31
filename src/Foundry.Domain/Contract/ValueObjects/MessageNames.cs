namespace Foundry.Domain.Contract;

/// <summary>
/// The names of the messages of two shapes of an Events API, side of a channel by side. A contract written again in another
/// version of AsyncAPI may write <c>orderCreated</c> where the other writes <c>OrderCreated</c>, or give no name to a message
/// the other names. Such a message is the same one: it takes one name in both shapes, so that only what it says is compared.
/// A name written otherwise in the same version of AsyncAPI, or that both messages give themselves, is another name: those who
/// receive the message may tell it by that very name.
/// </summary>
internal sealed class MessageNames
{
    /// <summary>What a message without a name is called by: its rank on its side of the channel, <c>#1</c>.</summary>
    private const char Unnamed = '#';

    private readonly Dictionary<FactPlace, FactPlace> current = [];
    private readonly Dictionary<FactPlace, FactPlace> proposed = [];

    public static MessageNames Of(ShapeFacts current, ShapeFacts proposed)
    {
        var names = new MessageNames();
        var after = MessagesOf(proposed);
        var writing = new MessageWriting(current, proposed);
        foreach (var side in MessagesOf(current))
        {
            names.Pair([.. side], [.. after[side.Key]], writing);
        }

        return names;
    }

    public ShapeFacts OfCurrent(ShapeFacts facts) => Renamed(facts, current);

    public ShapeFacts OfProposed(ShapeFacts facts) => Renamed(facts, proposed);

    /// <summary>Pairs the messages of one side: by their very name first, then by a name written otherwise, then those one of the contracts does not name, by rank.</summary>
    private void Pair(IReadOnlyList<FactPlace> before, IReadOnlyList<FactPlace> after, MessageWriting writing)
    {
        var paired = before.ToHashSet();
        paired.IntersectWith(after);
        foreach (var (was, becomes) in WrittenOtherwise(Without(before, paired), Without(after, paired), writing))
        {
            proposed[becomes] = was;
            paired.UnionWith([was, becomes]);
        }

        PairByRank(Without(before, paired), Without(after, paired));
    }

    /// <summary>Each message with the one whose name has the same letters and digits, the first of them on each side.</summary>
    private static List<(FactPlace Was, FactPlace Becomes)> WrittenOtherwise(IReadOnlyList<FactPlace> before, IReadOnlyList<FactPlace> after, MessageWriting writing)
    {
        var written = before.Where(IsWritten).ToLookup(Plain);
        return
        [
            .. from becomes in after.Where(IsWritten).DistinctBy(Plain)
               from was in written[Plain(becomes)].Take(1)
               where writing.MayDiffer(was, becomes)
               select (was, becomes),
        ];
    }

    private void PairByRank(IReadOnlyList<FactPlace> before, IReadOnlyList<FactPlace> after)
    {
        foreach (var (was, becomes) in before.Zip(after))
        {
            Name(was, becomes);
        }
    }

    /// <summary>Gives the one without a name the name of the other; two messages of different names stay two messages.</summary>
    private void Name(FactPlace was, FactPlace becomes)
    {
        if (IsUnnamed(was))
        {
            current[was] = becomes;
            return;
        }

        if (IsUnnamed(becomes))
        {
            proposed[becomes] = was;
        }
    }

    private static List<FactPlace> Without(IReadOnlyList<FactPlace> places, HashSet<FactPlace> known) => [.. places.Where(place => !known.Contains(place))];

    private static ILookup<string, FactPlace> MessagesOf(ShapeFacts facts) =>
        facts.Values.Where(fact => fact.Facet.Kind == FacetKind.Message).ToLookup(fact => fact.Place.Operation, fact => fact.Place);

    /// <summary>Whether a message has a name with letters or digits, which may be written otherwise.</summary>
    private static bool IsWritten(FactPlace message) => !IsUnnamed(message) && Plain(message).Length > 0;

    private static bool IsUnnamed(FactPlace message) => NameOf(message).StartsWith(Unnamed);

    private static string NameOf(FactPlace message) => message.Segments[^1];

    /// <summary>The letters and digits of a name, whatever their case.</summary>
    private static string Plain(FactPlace message) => string.Concat(NameOf(message).Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static ShapeFacts Renamed(ShapeFacts facts, Dictionary<FactPlace, FactPlace> names) =>
        names.Count == 0 ? facts : new ShapeFacts(facts.Values.Select(fact => Renamed(fact, names)));

    private static ShapeFact Renamed(ShapeFact fact, Dictionary<FactPlace, FactPlace> names) =>
        fact.Place.Enclosing().FirstOrDefault(names.ContainsKey) is { } from ? fact with { Place = fact.Place.Relocated(from, names[from]) } : fact;
}
