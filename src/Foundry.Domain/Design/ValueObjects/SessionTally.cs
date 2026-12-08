namespace Foundry.Domain.Design;

/// <summary>
/// How many sessions follow a sequence, counted apart by what correlates them: the header, or the trace id alone
/// (§14 H9).
/// </summary>
public sealed record SessionTally(int Header, int Trace)
{
    /// <summary>The tally of one session correlated by this source.</summary>
    internal static SessionTally Of(CorrelationSource source) =>
        source == CorrelationSource.Header ? new SessionTally(1, 0) : new SessionTally(0, 1);

    /// <summary>Both tallies together.</summary>
    internal SessionTally Plus(SessionTally other) => new(Header + other.Header, Trace + other.Trace);

    /// <summary>Every session that follows the sequence.</summary>
    public int Sessions() => Header + Trace;
}
