namespace Foundry.Domain.Contract;

/// <summary>
/// The channels one of two contracts tells the direction of and the other does not. Such a channel is still there: it is neither removed
/// nor added. When the other holds it in another file, which may say either direction, what is on the side the first tells is left out of
/// the comparison: the channel is told not compared, never removed.
/// </summary>
internal static class ChannelSides
{
    /// <summary>The facts of both shapes that tell something of a channel the other one knows alike.</summary>
    public static (ShapeFacts Current, ShapeFacts Proposed) Known(ShapeFacts current, ShapeFacts proposed) =>
        (KnownTo(proposed, current), KnownTo(current, proposed));

    private static ShapeFacts KnownTo(ShapeFacts other, ShapeFacts facts)
    {
        var sides = other.Values.Where(IsChannel).Select(fact => fact.Place).ToHashSet();
        if (sides.Count == 0)
        {
            return facts;
        }

        var hidden = other.Values.Where(fact => fact.Facet.Kind == FacetKind.Elsewhere).SelectMany(fact => fact.Place.Sides()).Except(sides).Select(side => side.Operation).ToHashSet();
        return new ShapeFacts(facts.Values.Where(fact => !hidden.Contains(fact.Place.Operation) && !(IsChannel(fact) && fact.Place.Sides().Any(sides.Contains))));
    }

    private static bool IsChannel(ShapeFact fact) => fact.Facet.Kind == FacetKind.Channel;
}
