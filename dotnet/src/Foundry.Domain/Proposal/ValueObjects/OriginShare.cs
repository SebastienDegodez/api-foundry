namespace Foundry.Domain.Proposal;

/// <summary>
/// How many values of a review item one kind of origin gave (E4.6): one share of its <see cref="ConfidenceScore"/>.
/// </summary>
public sealed record OriginShare(OriginKind Kind, int Values)
{
    internal decimal Weighed()
    {
        return Kind.Weight() * Values;
    }
}
