namespace Foundry.Domain.Catalogue;

/// <summary>The divergences counted of an API, and how they were read (EP-001-S10).</summary>
public sealed record DivergenceCheck(DivergenceCounts Counts, DivergenceReading Reading)
{
    /// <summary>When they were checked: the start of the last hour of counts read.</summary>
    public DateTimeOffset CheckedAt => Reading.At;

    /// <summary>Whether the team settled each of them: none is left that it did not accept.</summary>
    public bool AreSettled() => !AnyUnaccepted();

    /// <summary>Whether at least one of them is not accepted.</summary>
    internal bool AnyUnaccepted() => Counts.AnyUnaccepted();
}

/// <summary>
/// How the divergences of an API were read: the start of the last hour of counts, and whether every count and every decision of the
/// teams could be read. When not, a divergence may be missing, and one a team accepted may look as if it had not.
/// </summary>
public sealed record DivergenceReading(DateTimeOffset At, bool Whole);
