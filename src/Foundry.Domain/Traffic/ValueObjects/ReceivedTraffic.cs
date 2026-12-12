namespace Foundry.Domain.Traffic;

/// <summary>One reception kept in a team space's exchange log: when it arrived and what it gave (E2.7, §11 Données).</summary>
public sealed record ReceivedTraffic(DateTimeOffset ReceivedAt, Reception Reception)
{
    /// <summary>Whether it is still kept when the oldest kept reception is that one.</summary>
    internal bool KeptSince(DateTimeOffset oldest) => ReceivedAt >= oldest;

    /// <summary>Its exchanges, in arrival order, each told with when it was received (FR-102).</summary>
    internal IEnumerable<T> ExchangesTold<T>(Func<DateTimeOffset, Exchange, T> told) =>
        Reception.ExchangesTold(exchange => told(ReceivedAt, exchange));
}
