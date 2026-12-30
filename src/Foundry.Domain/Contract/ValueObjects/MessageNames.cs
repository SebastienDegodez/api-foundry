namespace Foundry.Domain.Contract;

/// <summary>
/// The names of the messages of two shapes of an Events API, side of a channel by side: a contract written again in another
/// version of AsyncAPI may write <c>orderCreated</c> where the other writes <c>OrderCreated</c>, or give no name to a message
/// the other names. Such a message is the same one: it takes one name in both shapes, so that only what it says is compared.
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
        foreach (var side in MessagesOf(current))
        {
            names.Pair([.. side], [.. after[side.Key]]);
        }

        return names;
    }

    public ShapeFacts OfCurrent(ShapeFacts facts) => Renamed(facts, current);

    public ShapeFacts OfProposed(ShapeFacts facts) => Renamed(facts, proposed);

    /// <summary>Pairs the messages of one side: by their very name first, then by a name written otherwise, then those one of the contracts does not name, by rank.</summary>
    private void Pair(List<FactPlace> before, List<FactPlace> after)
    {
        var known = before.ToHashSet();
        known.IntersectWith(after);
        before.RemoveAll(known.Contains);
        after.RemoveAll(known.Contains);
        PairByWriting(before, after);
        PairByRank(before, after);
    }

    private void PairByWriting(List<FactPlace> before, List<FactPlace> after)
    {
        var written = before.ToLookup(Plain);
        foreach (var place in after.Where(place => Plain(place).Length > 0 && !IsUnnamed(place)).DistinctBy(Plain).ToList())
        {
            var same = written[Plain(place)].FirstOrDefault(other => !IsUnnamed(other));
            Same(same, place, before, after);
        }
    }

    private void Same(FactPlace? before, FactPlace after, List<FactPlace> left, List<FactPlace> right)
    {
        if (before is null)
        {
            return;
        }

        proposed[after] = before;
        left.Remove(before);
        right.Remove(after);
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

    private static ILookup<string, FactPlace> MessagesOf(ShapeFacts facts) =>
        facts.Values.Where(fact => fact.Facet.Kind == FacetKind.Message).ToLookup(fact => fact.Place.Operation, fact => fact.Place);

    private static bool IsUnnamed(FactPlace message) => NameOf(message).StartsWith(Unnamed);

    private static string NameOf(FactPlace message) => message.Segments[^1];

    /// <summary>The letters and digits of a name, whatever their case.</summary>
    private static string Plain(FactPlace message) => string.Concat(NameOf(message).Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static ShapeFacts Renamed(ShapeFacts facts, Dictionary<FactPlace, FactPlace> names) =>
        names.Count == 0 ? facts : new ShapeFacts(facts.Values.Select(fact => Renamed(fact, names)));

    private static ShapeFact Renamed(ShapeFact fact, Dictionary<FactPlace, FactPlace> names) =>
        fact.Place.Enclosing().FirstOrDefault(names.ContainsKey) is { } from ? fact with { Place = fact.Place.Relocated(from, names[from]) } : fact;
}
