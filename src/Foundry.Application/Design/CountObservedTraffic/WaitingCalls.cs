using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The calls of a team space that wait for Microcks: received while it did not answer, they reach an API only its contracts
/// or its labels could tell. Each is known by its place in the traffic the replica keeps, never by its content, with the
/// APIs it was already counted for, so that it is counted once for each. Kept in memory, as that traffic is.
/// </summary>
internal sealed class WaitingCalls(IReadOnlyDictionary<WaitingCalls.Place, IReadOnlySet<ApiIdentity>> calls)
{
    internal static WaitingCalls None { get; } = new(new Dictionary<Place, IReadOnlySet<ApiIdentity>>());

    /// <summary>The moment to read the traffic after, so as to read these calls and those received after the last one counted.</summary>
    internal DateTimeOffset? ReadAfter(DateTimeOffset? lastCounted) =>
        lastCounted is { } last ? calls.Keys.Select(place => place.ReceivedAt.AddTicks(-1)).DefaultIfEmpty(last).Min() : null;

    /// <summary>Of what was read, the calls received after the last one counted and those that wait, each with the APIs it was counted for.</summary>
    internal IReadOnlyList<Uncounted> Among(IReadOnlyList<ReceivedExchange> read, DateTimeOffset? lastCounted) =>
        [.. read.GroupBy(received => received.ReceivedAt)
            .SelectMany(reception => reception.Select((received, rank) => (Place: new Place(reception.Key, rank), received.Exchange)))
            .Where(call => lastCounted is null || call.Place.ReceivedAt > lastCounted || calls.ContainsKey(call.Place))
            .Select(call => new Uncounted(call.Place, call.Exchange, calls.GetValueOrDefault(call.Place) ?? new HashSet<ApiIdentity>()))];

    /// <summary>Where a call is in the traffic kept: when it was received and its rank among those received at that moment.</summary>
    internal readonly record struct Place(DateTimeOffset ReceivedAt, int Rank);

    /// <summary>A call to count, but for the APIs it was already counted for.</summary>
    internal sealed record Uncounted(Place Place, ObservedExchange Exchange, IReadOnlySet<ApiIdentity> CountedFor);
}
