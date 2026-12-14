using Foundry.Application.Shared.Traffic;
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
/// replica counts since it started, when this use case is built for it. A pass with nothing received writes nothing; the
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

    public void Handle(CountObservedTrafficCommand command)
    {
        var replica = new ReplicaId(command.Replica);
        foreach (var teamSpaceId in observedExchanges.TeamSpaces())
        {
            Count(teamSpaceId, replica);
        }
    }

    private void Count(TeamSpaceId teamSpaceId, ReplicaId replica)
    {
        var uncounted = new UncountedReceptions(sources, observedExchanges, started, teamSpaceId);
        var kept = counts.Find(teamSpaceId, replica);
        if (kept is null)
        {
            Save(ReplicaTrafficCounts.Begin(teamSpaceId, replica, uncounted));
            return;
        }

        if (kept.Count(uncounted, observedExchanges.OldestKept(teamSpaceId)))
        {
            counts.Save(kept);
        }
    }

    private void Save(ReplicaTrafficCounts? first)
    {
        if (first is not null)
        {
            counts.Save(first);
        }
    }

    /// <summary>
    /// The receptions of the team space the replica has not counted yet, read from Traffic observation's open host service
    /// and counted on demand: the counts of each API the team space owns or shares, an API in both sources being one,
    /// hour by hour.
    /// </summary>
    private sealed class UncountedReceptions(
        ITrafficDesignSources sources, IObservedExchanges observedExchanges, CountingSince started, TeamSpaceId teamSpaceId) : IUncountedReceptions
    {
        public CountedReceptions? Every() => Counted(observedExchanges.ReceivedAfter(teamSpaceId, null));

        public CountedReceptions? After(DateTimeOffset lastCounted) => Counted(observedExchanges.ReceivedAfter(teamSpaceId, lastCounted));

        private CountedReceptions? Counted(IReadOnlyList<ReceivedExchange> received)
        {
            if (received.Count == 0)
            {
                return null;
            }

            var hours = received.ToDictionary(exchange => exchange.Exchange, exchange => CountedHour.Of(exchange.ReceivedAt));
            return new CountedReceptions(
                new CountedPeriod(started, received.Max(exchange => exchange.ReceivedAt)),
                Hours(TrafficCalls.Of(sources, teamSpaceId, [.. received.Select(exchange => exchange.Exchange)]), exchange => hours[exchange]));
        }

        private HourlyCounts Hours(TrafficCalls.Observed observed, Func<ObservedExchange, CountedHour> hourOf)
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
    }
}
