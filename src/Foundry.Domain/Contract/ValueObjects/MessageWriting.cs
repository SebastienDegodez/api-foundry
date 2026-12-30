namespace Foundry.Domain.Contract;

/// <summary>
/// How two contracts write the names of their messages: only another major version of AsyncAPI may write the name of the same message
/// otherwise, and never when both messages give themselves their name, which those who receive them may tell them by.
/// </summary>
internal sealed class MessageWriting(ShapeFacts current, ShapeFacts proposed)
{
    private readonly bool rewritten = !EditionsOf(current).SetEquals(EditionsOf(proposed));
    private readonly (HashSet<FactPlace> Before, HashSet<FactPlace> After) own = (OwnNamesOf(current), OwnNamesOf(proposed));

    /// <summary>Whether these two messages, whose names are written otherwise, may be the same one.</summary>
    public bool MayDiffer(FactPlace was, FactPlace becomes) => rewritten && !(own.Before.Contains(was) && own.After.Contains(becomes));

    private static HashSet<string> EditionsOf(ShapeFacts facts) => [.. facts.Values.Where(fact => fact.Facet.Kind == FacetKind.Edition).Select(fact => fact.Facet.Value)];

    private static HashSet<FactPlace> OwnNamesOf(ShapeFacts facts) => [.. facts.Values.Where(fact => fact.Facet.Kind == FacetKind.OwnName).Select(fact => fact.Place)];
}
