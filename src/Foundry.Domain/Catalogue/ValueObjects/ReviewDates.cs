namespace Foundry.Domain.Catalogue;

/// <summary>When a contract was proposed and, once a person decided on it, when they decided (NFR-03).</summary>
public sealed record ReviewDates(DateTimeOffset ProposedAt, DateTimeOffset? DecidedAt)
{
    /// <summary>The date the card shows: that of the decision once decided, that of the proposal while in review.</summary>
    public DateTimeOffset Shown() => DecidedAt ?? ProposedAt;
}
