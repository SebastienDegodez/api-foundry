using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="CountObservedTrafficCommand"/> (FR-102, FR-103, NFR-02): counts the exchanges the replica received
/// since its last pass, by team space and API, the calls per operation, the calls each declared field appears in and the
/// calls per divergence of <c>diff.classifier v1</c>, and keeps these counts, never a value. The exchanges counted are
/// those <see cref="ListFieldDivergencesUseCase"/> compares: those of the flows bound to an API the team space owns or
/// shares, an API in both sources being one, and the HAR calls its paths match; each in the hour it was received. The
/// replica counts since it started, when this use case is built for it. Its sources stand for a Microcks that does not answer
/// with what was read in it last (<see cref="IMicrocksLastReadingGateway"/>), so that the calls of its outage are counted too. While the
/// repository of the team space does not answer, the calls only its contracts could bind wait for a pass it answers
/// (<see cref="WaitingCalls"/>). A pass with nothing received writes nothing; the
/// hours that left the team's retention are no longer kept.
/// </summary>
public sealed class CountObservedTrafficUseCase(
    ITrafficDesignSources sources,
    IObservedExchanges observedExchanges,
    IReplicaTrafficCountsRepository counts,
    TimeProvider clock)
{
    // Sources: the contracts, bindings and decisions the counts compare with; observed exchanges: the receptions since the last count, and those that wait.
    private readonly CountingSince started = new(clock.GetUtcNow());

    // By team space, the calls of its traffic that wait for its repository; the passes of a replica never overlap.
    private readonly Dictionary<TeamSpaceId, WaitingCalls> waiting = [];

    /// <summary>The team spaces a pass looked at last: nothing is kept of those whose traffic has all gone.</summary>
    internal IReadOnlyCollection<TeamSpaceId> WaitingSpaces => waiting.Keys;

    public async Task HandleAsync(CountObservedTrafficCommand command, CancellationToken cancellationToken)
    {
        var replica = new ReplicaId(command.Replica);
        var teamSpaces = await observedExchanges.TeamSpacesAsync(cancellationToken);
        foreach (var gone in waiting.Keys.Except(teamSpaces))
        {
            waiting.Remove(gone);
        }

        foreach (var teamSpaceId in teamSpaces)
        {
            await CountAsync(teamSpaceId, replica, cancellationToken);
        }
    }

    private async ValueTask CountAsync(TeamSpaceId teamSpaceId, ReplicaId replica, CancellationToken cancellationToken)
    {
        var kept = await counts.FindAsync(teamSpaceId, replica, cancellationToken);
        // The aggregate says which reception it counted last: a first pass asks and changes nothing, then the receptions after
        // that one are read and a second pass counts them.
        var asked = new Asked();
        kept?.Count(asked, DateTimeOffset.MinValue);
        var (read, stillWaiting) = await CountedAsync(teamSpaceId, asked.Last, cancellationToken);
        var later = new Received(read);
        if (kept is null)
        {
            await SaveAsync(ReplicaTrafficCounts.Begin(teamSpaceId, replica, later), cancellationToken);
        }
        else if (kept.Count(later, await observedExchanges.OldestKeptAsync(teamSpaceId, cancellationToken)))
        {
            await counts.SaveAsync(kept, cancellationToken);
        }

        // Once the counts are saved only: a pass that failed is done again whole.
        waiting[teamSpaceId] = stillWaiting;
    }

    private async ValueTask SaveAsync(ReplicaTrafficCounts? first, CancellationToken cancellationToken)
    {
        if (first is not null)
        {
            await counts.SaveAsync(first, cancellationToken);
        }
    }

    /// <summary>
    /// The counts of the calls of the team space received after that reception (every one when none) and of those that waited
    /// for its repository, read from Traffic observation's open host service: the counts of each API the team space owns or shares,
    /// an API in both sources being one, hour by hour; none when nothing was received and no call that waited is counted.
    /// With them, the calls that wait for the next pass.
    /// </summary>
    private async ValueTask<(CountedReceptions? Counted, WaitingCalls Waiting)> CountedAsync(
        TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted, CancellationToken cancellationToken)
    {
        var waited = waiting.GetValueOrDefault(teamSpaceId, WaitingCalls.None);
        var read = await observedExchanges.ReceivedAfterAsync(teamSpaceId, waited.ReadAfter(lastCounted), cancellationToken);
        var calls = waited.Among(read, lastCounted).ToDictionary(call => call.Exchange);
        if (calls.Count == 0)
        {
            return (null, WaitingCalls.None);
        }

        var observed = await TrafficReads.Of(sources).ObservedAsync(teamSpaceId, [.. calls.Keys], cancellationToken);
        var hours = Hours(teamSpaceId, observed, calls);
        var last = calls.Values.Select(call => call.Place.ReceivedAt).Append(lastCounted ?? DateTimeOffset.MinValue).Max();
        return (
            last == lastCounted && hours.IsEmpty() ? null : new CountedReceptions(new CountedPeriod(started, last), hours),
            observed.Read.Unreached.Contains(TeamContract.Git) ? Waiting(teamSpaceId, observed, calls) : WaitingCalls.None);
    }

    /// <summary>
    /// The calls the repository may still tell an API for: those bound to none, of an unmatched flow or of a HAR file, which
    /// may reach one more; a call of a flow bound to an API is counted for good.
    /// </summary>
    private static WaitingCalls Waiting(
        TeamSpaceId teamSpaceId, TrafficCalls.Observed observed, Dictionary<ObservedExchange, WaitingCalls.Uncounted> calls)
    {
        IReadOnlyList<ApiIdentity> compared = [.. Compared(teamSpaceId, observed).Select(contract => contract.Api)];
        return new WaitingCalls(observed.Exchanges
            .Where(exchange => exchange.Api is null)
            .ToDictionary(
                exchange => calls[exchange.Exchange].Place,
                IReadOnlySet<ApiIdentity> (exchange) => calls[exchange.Exchange].CountedFor.Union(compared.Where(exchange.Reaches)).ToHashSet()));
    }

    private static HourlyCounts Hours(
        TeamSpaceId teamSpaceId, TrafficCalls.Observed observed, Dictionary<ObservedExchange, WaitingCalls.Uncounted> calls) =>
        HourlyCounts.Of(Compared(teamSpaceId, observed).SelectMany(contract => Hours(contract, observed, calls)));

    /// <summary>The contracts the calls are compared with, one for each API the team space owns or shares.</summary>
    private static IEnumerable<RestContract> Compared(TeamSpaceId teamSpaceId, TrafficCalls.Observed observed) =>
        observed.Read.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Select(contract => contract.Contract)
            .DistinctBy(contract => contract.Api);

    /// <summary>
    /// The counts of the calls of the contract, hour by hour; a call whose reading fails is counted unread by the
    /// comparison itself (<see cref="ComparedCalls"/>), and a contract whose comparison fails otherwise is left out of
    /// the pass, never failing the counts of the others (§11 Données).
    /// </summary>
    private static IReadOnlyList<KeyValuePair<ApiHour, ApiTrafficCounts>> Hours(
        RestContract contract, TrafficCalls.Observed observed, Dictionary<ObservedExchange, WaitingCalls.Uncounted> calls)
    {
        try
        {
            return [.. observed.ForApi(contract.Api)
                .Where(exchange => !calls[exchange].CountedFor.Contains(contract.Api))
                .GroupBy(exchange => CountedHour.Of(calls[exchange].Place.ReceivedAt))
                .Select(hour => KeyValuePair.Create(
                    new ApiHour(contract.Api, hour.Key),
                    new ComparedCalls(hour.Select(TrafficCalls.Compared)).Count(contract, observed.Decisions)))];
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            return [];
        }
    }

    /// <summary>The receptions already read: the aggregate takes them as it asks for them.</summary>
    private sealed class Received(CountedReceptions? read) : IUncountedReceptions
    {
        public CountedReceptions? Every() => read;

        public CountedReceptions? After(DateTimeOffset lastCounted) => read;
    }

    /// <summary>Notes the reception the aggregate counted last, when it asks for those after it; answers none, so that nothing changes.</summary>
    private sealed class Asked : IUncountedReceptions
    {
        public DateTimeOffset? Last { get; private set; }

        public CountedReceptions? Every() => null;

        public CountedReceptions? After(DateTimeOffset lastCounted)
        {
            Last = lastCounted;
            return null;
        }
    }
}
