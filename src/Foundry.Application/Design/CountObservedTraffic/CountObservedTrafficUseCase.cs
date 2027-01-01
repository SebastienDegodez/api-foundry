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
/// replica counts since it started, when this use case is built for it. A pass with nothing received writes nothing. Nor
/// does one Microcks leaves unanswered: what it received waits for the next pass, unless this one is the last. The
/// hours that left the team's retention are no longer kept.
/// </summary>
public sealed class CountObservedTrafficUseCase(
    ITrafficDesignSources sources,
    IObservedExchanges observedExchanges,
    IReplicaTrafficCountsRepository counts,
    TimeProvider clock)
{
    // Sources: the contracts, bindings and decisions the counts compare with; observed exchanges: the receptions since the last count.
    private readonly CountingSince started = new(clock.GetUtcNow());

    public async Task HandleAsync(CountObservedTrafficCommand command, CancellationToken cancellationToken)
    {
        var replica = new ReplicaId(command.Replica);
        foreach (var teamSpaceId in await observedExchanges.TeamSpacesAsync(cancellationToken))
        {
            await CountAsync(teamSpaceId, replica, command.Last, cancellationToken);
        }
    }

    private async ValueTask CountAsync(TeamSpaceId teamSpaceId, ReplicaId replica, bool last, CancellationToken cancellationToken)
    {
        var kept = await counts.FindAsync(teamSpaceId, replica, cancellationToken);
        if (kept is null)
        {
            await SaveAsync(ReplicaTrafficCounts.Begin(teamSpaceId, replica, new Received(await CountedAsync(teamSpaceId, null, last, cancellationToken))), cancellationToken);
            return;
        }

        // The aggregate says which reception it counted last: a first pass asks and changes nothing, then the receptions after
        // that one are read and a second pass counts them.
        var asked = new Asked();
        kept.Count(asked, DateTimeOffset.MinValue);
        var later = new Received(await CountedAsync(teamSpaceId, asked.Last, last, cancellationToken));
        if (kept.Count(later, await observedExchanges.OldestKeptAsync(teamSpaceId, cancellationToken)))
        {
            await counts.SaveAsync(kept, cancellationToken);
        }
    }

    private async ValueTask SaveAsync(ReplicaTrafficCounts? first, CancellationToken cancellationToken)
    {
        if (first is not null)
        {
            await counts.SaveAsync(first, cancellationToken);
        }
    }

    /// <summary>
    /// The counts of the receptions of the team space received after that one (every one when none), read from Traffic
    /// observation's open host service: the counts of each API the team space owns or shares, an API in both sources being
    /// one, hour by hour; none when nothing was received, or when Microcks may bind them at a later pass.
    /// </summary>
    private async ValueTask<CountedReceptions?> CountedAsync(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted, bool last, CancellationToken cancellationToken)
    {
        var received = await observedExchanges.ReceivedAfterAsync(teamSpaceId, lastCounted, cancellationToken);
        if (received.Count == 0)
        {
            return null;
        }

        var hours = received.ToDictionary(exchange => exchange.Exchange, exchange => CountedHour.Of(exchange.ReceivedAt));
        var observed = await TrafficReads.Of(sources).ObservedAsync(teamSpaceId, [.. received.Select(exchange => exchange.Exchange)], cancellationToken);
        if (observed.MicrocksMayAnswerLater && !last)
        {
            return null;
        }

        return new CountedReceptions(
            new CountedPeriod(started, received.Max(exchange => exchange.ReceivedAt)),
            Hours(teamSpaceId, observed, exchange => hours[exchange]));
    }

    private static HourlyCounts Hours(TeamSpaceId teamSpaceId, TrafficCalls.Observed observed, Func<ObservedExchange, CountedHour> hourOf)
    {
        var counted = new HashSet<ApiIdentity>();
        return HourlyCounts.Of(observed.Read.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Where(contract => counted.Add(contract.Contract.Api))
            .SelectMany(contract => Hours(contract.Contract, observed, hourOf)));
    }

    /// <summary>
    /// The counts of the calls of the contract, hour by hour; a call whose reading fails is counted unread by the
    /// comparison itself (<see cref="ComparedCalls"/>), and a contract whose comparison fails otherwise is left out of
    /// the pass, never failing the counts of the others (§11 Données).
    /// </summary>
    private static IReadOnlyList<KeyValuePair<ApiHour, ApiTrafficCounts>> Hours(
        RestContract contract, TrafficCalls.Observed observed, Func<ObservedExchange, CountedHour> hourOf)
    {
        try
        {
            return [.. observed.ForApi(contract.Api)
                .GroupBy(hourOf)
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
