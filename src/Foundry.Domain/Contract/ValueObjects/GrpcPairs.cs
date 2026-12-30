namespace Foundry.Domain.Contract;

/// <summary>
/// What in the version proposed of a gRPC service is what in the version in force, under the same name or another one. On the wire a field is
/// its number and a message is what stands at its place: a field that keeps its number under a name the former version does not know is the
/// same field; a type found where another one was, each version alone knowing its name, is the same type.
/// </summary>
internal sealed class GrpcPairs
{
    private readonly Dictionary<FactPlace, FactPlace> formerOf = [];
    private readonly HashSet<FactPlace> paired = [];

    /// <summary>Each type and each member of the version proposed that the version in force has too, with its place there.</summary>
    internal IReadOnlyDictionary<FactPlace, FactPlace> FormerOf => formerOf;

    internal static GrpcPairs Of(GrpcVersion former, GrpcVersion proposed)
    {
        var pairs = new GrpcPairs();
        var next = new Queue<(string Was, string Becomes)>(former.Vocabulary.Described.Select(name => (name, name)).Concat(ExchangedIn(former, proposed)));
        while (next.TryDequeue(out var met))
        {
            pairs.Pair(met, former, proposed).ToList().ForEach(next.Enqueue);
        }

        return pairs;
    }

    /// <summary>What each method of both versions exchanges.</summary>
    private static IEnumerable<(string Was, string Becomes)> ExchangedIn(GrpcVersion former, GrpcVersion proposed) =>
        TypesAt(former.Elements.Exchanges().Select(place => (place, place)), FacetKind.Exchanges, former, proposed);

    /// <summary>The types named at both of these places by a fact of this kind.</summary>
    private static IEnumerable<(string Was, string Becomes)> TypesAt(IEnumerable<(FactPlace Was, FactPlace Becomes)> places, FacetKind kind, GrpcVersion former, GrpcVersion proposed) =>
        from place in places
        from was in former.Elements.ValuesAt(place.Was, kind)
        from becomes in proposed.Elements.ValuesAt(place.Becomes, kind)
        select (was, becomes);

    /// <summary>Pairs these two types, if they are the same one, and their members; gives the types their fields name, to pair in turn.</summary>
    private IEnumerable<(string Was, string Becomes)> Pair((string Was, string Becomes) met, GrpcVersion former, GrpcVersion proposed)
    {
        if (!MayBeTheSame(met, former, proposed) || former.Vocabulary.PlaceOf(met.Was) is not { } was || proposed.Vocabulary.PlaceOf(met.Becomes) is not { } becomes
            || !was.IsOfTheKindOf(becomes) || paired.Contains(was) || formerOf.ContainsKey(becomes))
        {
            return [];
        }

        Keep(was, becomes);
        var members = MembersOf(was, becomes, former.Elements, proposed.Elements);
        members.ForEach(member => Keep(member.Was, member.Becomes));
        return TypesAt(members, FacetKind.Named, former, proposed);
    }

    private static bool MayBeTheSame((string Was, string Becomes) met, GrpcVersion former, GrpcVersion proposed) =>
        met.Was == met.Becomes || !(proposed.Vocabulary.Knows(met.Was) || former.Vocabulary.Knows(met.Becomes));

    private void Keep(FactPlace was, FactPlace becomes)
    {
        paired.Add(was);
        formerOf[becomes] = was;
    }

    /// <summary>The members of both, by their name, then those of a new name that keep the number of one whose name is gone.</summary>
    private static List<(FactPlace Was, FactPlace Becomes)> MembersOf(FactPlace type, FactPlace proposedType, GrpcElements former, GrpcElements proposed)
    {
        var was = former.MembersOf(type).ToDictionary(NameOf, StringComparer.Ordinal);
        var becomes = proposed.MembersOf(proposedType).ToDictionary(NameOf, StringComparer.Ordinal);
        var gone = was.Where(member => !becomes.ContainsKey(member.Key)).DistinctBy(member => NumberIn(former, member.Value)).ToDictionary(member => NumberIn(former, member.Value), member => member.Value);
        return
        [
            .. was.Where(member => becomes.ContainsKey(member.Key)).Select(member => (member.Value, becomes[member.Key])),
            .. becomes.Where(member => !was.ContainsKey(member.Key)).DistinctBy(member => NumberIn(proposed, member.Value))
                .Where(member => gone.ContainsKey(NumberIn(proposed, member.Value))).Select(member => (gone[NumberIn(proposed, member.Value)], member.Value)),
        ];
    }

    private static string NumberIn(GrpcElements elements, FactPlace member) => elements.ValueAt(member, FacetKind.Number) ?? string.Empty;

    private static string NameOf(FactPlace member) => member.Segments[^1];
}
