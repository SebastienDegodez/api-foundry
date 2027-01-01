namespace Foundry.Domain.Contract;

/// <summary>
/// The types two versions of a GraphQL schema, or of a gRPC service, both use alike. A type only one of them sends, or only one of them reads, tells nothing
/// of its own: what names it, an argument, a field or an operation removed or added, is the change its clients see.
/// </summary>
internal static class SharedTypes
{
    /// <summary>The facts of both shapes, without those of a type the other one does not use so, but that it is not declared: nothing tells what it is.</summary>
    public static (ShapeFacts Current, ShapeFacts Proposed) Known(ShapeFacts current, ShapeFacts proposed) =>
        (KnownTo(proposed, current), KnownTo(current, proposed));

    private static ShapeFacts KnownTo(ShapeFacts other, ShapeFacts facts)
    {
        var used = other.Values.Where(IsOfAType).Select(UseOf).ToHashSet();
        return new ShapeFacts(facts.Values.Where(fact => !IsOfAType(fact) || fact.Facet.Kind.NotCompared || used.Contains(UseOf(fact))));
    }

    private static bool IsOfAType(ShapeFact fact) => fact.Place.IsOfAType();

    /// <summary>The type, and whether it is sent or read.</summary>
    private static (string Type, string Part) UseOf(ShapeFact fact) => (fact.Place.Operation, fact.Place.Part);
}
