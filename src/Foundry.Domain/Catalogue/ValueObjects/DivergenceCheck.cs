namespace Foundry.Domain.Catalogue;

/// <summary>The divergences counted of an API and when they were checked: the start of the last hour of counts read (EP-001-S10).</summary>
public sealed record DivergenceCheck(DivergenceCounts Counts, DateTimeOffset CheckedAt)
{
    /// <summary>Whether at least one of them is not accepted.</summary>
    internal bool AnyUnaccepted() => Counts.AnyUnaccepted();
}
