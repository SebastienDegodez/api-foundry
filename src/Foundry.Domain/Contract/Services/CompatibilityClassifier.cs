using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// <c>diff.classifier v1</c> (E1.14, E1.12, PRD §8): compares the shape of a contract with the shape of the contract
/// proposed to replace it and classifies every difference, breaking, compatible or risky for clients. A fact of the
/// current shape the proposed one no longer holds is removed, a new fact added. An operation, a response, a parameter or
/// a property removed or added holds the facts under it: they are not listed again, and the verdict of the change is the
/// worst of its own and of its required flag (a property added as required to a request breaks its clients). The changes
/// that may hold one are looked up by place (<see cref="ChangeIndex"/>), so a large contract is classified in time
/// proportional to its changes. The shapes of an Events API are compared alike, a message the API receives as a request, one
/// it sends as a response, once their messages bear the same names (<see cref="MessageNames"/>) and the direction of each channel is known in both (<see cref="ChannelSides"/>); what a contract writes in a
/// way Foundry does not compare is reported as such, never as unchanged (<see cref="BlindSpots"/>). The operations and the types of a GraphQL
/// schema are compared alike, each type once (<see cref="SharedTypes"/>), what a client sends as a request, what it reads as a response; the
/// operations that lead to a type that changes are told with it (<see cref="SchemaLinks"/>). Two versions of a gRPC service are first told
/// in the same words (<see cref="GrpcAlignment"/>), since a field is its number there, then compared alike. Pure and deterministic.
/// </summary>
public static class CompatibilityClassifier
{
    /// <summary>The algorithm and its version, as every classification cites it.</summary>
    public static AlgorithmReference Algorithm => new("diff.classifier", 1);

    public static CompatibilityReport Classify(ContractShape current, ContractShape proposed)
    {
        var (former, next) = GrpcAlignment.Of(current.Facts, proposed.Facts);
        var names = MessageNames.Of(former, next);
        var (before, after) = ChannelSides.Known(names.OfCurrent(former), names.OfProposed(next));
        var (used, proposedUse) = SharedTypes.Known(before, after);
        var changes = Classified(BlindSpots.Of(used, proposedUse));
        return new CompatibilityReport(new ReachingChanges(changes, Reached(changes, SchemaLinks.Of(former, next))), current.Version);
    }

    /// <summary>Each type of a GraphQL schema or of a gRPC service that changes, with the operations that lead to it in either version.</summary>
    private static ValueList<ReachedType> Reached(ClassifiedChanges changes, SchemaLinks links) =>
        [.. changes.Values.Select(classified => classified.Change.Fact.Place).Where(place => place.IsOfAType()).Select(place => place.Whole()).Distinct().Select(links.Reached)];

    private static ClassifiedChanges Classified(BlindSpots seen)
    {
        var (current, proposed) = seen.Compared;
        var before = new ImplicitAlternatives(proposed).Aligned(current);
        var after = new ImplicitAlternatives(current).Aligned(proposed);
        var changes = Changes(before.MissingFrom(after), ChangeSign.Removed).Concat(Changes(after.MissingFrom(before), ChangeSign.Added)).ToList();
        var index = ChangeIndex.Of(changes);
        return new ClassifiedChanges(changes.Where(change => !index.Held(change)).Select(change => new ClassifiedChange(change, index.Verdict(change))))
        {
            NotCompared = seen.NotHeldBy(changes),
        };
    }

    private static IEnumerable<ContractChange> Changes(IEnumerable<ShapeFact> facts, ChangeSign sign) =>
        facts.Where(fact => fact.Facet.Kind.Compared).Select(fact => new ContractChange(fact, sign));
}
