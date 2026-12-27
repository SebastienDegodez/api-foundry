namespace Foundry.Domain.Catalogue;

/// <summary>The divergences counted of an API and when they were checked: the start of the last hour of counts read (EP-001-S10).</summary>
public sealed record DivergenceCheck(DivergenceCounts Counts, DateTimeOffset CheckedAt)
{
    /// <summary>Whether the team settled each of them: none is left that it did not accept.</summary>
    public bool AreSettled() => !AnyUnaccepted();

    /// <summary>Whether at least one of them is not accepted.</summary>
    internal bool AnyUnaccepted() => Counts.AnyUnaccepted();
}

/// <summary>
/// What a pass read of the divergences of an API: those counted, none without traffic, and whether every count and every decision of the
/// teams could be read. When not, a divergence, or all the traffic of the API, may be missing, and one a team accepted may look as if it
/// had not.
/// </summary>
public sealed record DivergenceReading(DivergenceCheck? Check, bool Whole);
