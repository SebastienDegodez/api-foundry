using Foundry.Application.Shared.Traffic;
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
/// hours that left the retention are no longer kept (Q2).
/// </summary>
public sealed class CountObservedTrafficUseCase(
    TrafficFlows flows,
    ListObservedExchangesUseCase observedExchanges,
    IPathDecisionJournalGateway pathDecisions,
    IReplicaTrafficCountsRepository counts,
    TimeProvider clock)
{
    private readonly TrafficCalls calls = new(flows, observedExchanges, pathDecisions);
    private readonly DateTimeOffset started = clock.GetUtcNow();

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
        var kept = counts.Find(teamSpaceId, replica);
        var received = observedExchanges.ReceivedAfter(teamSpaceId, kept?.LastCounted());
        if (received.Count == 0)
        {
            return;
        }

        var hours = received.ToDictionary(exchange => exchange.Exchange, exchange => CountSlice.Of(exchange.ReceivedAt));
        var counted = new CountedReceptions(
            new CountedPeriod(started, received.Max(exchange => exchange.ReceivedAt)),
            Slices(teamSpaceId, calls.Of(teamSpaceId, [.. received.Select(exchange => exchange.Exchange)]), exchange => hours[exchange]));
        if (kept is null)
        {
            counts.Save(teamSpaceId, ReplicaTrafficCounts.Begin(replica, counted));
            return;
        }

        kept.Count(counted, observedExchanges.OldestKept(teamSpaceId));
        counts.Save(teamSpaceId, kept);
    }

    /// <summary>The counts of each API the team space owns or shares, an API in both sources being one, hour by hour.</summary>
    private static SliceCounts Slices(TeamSpaceId teamSpaceId, TrafficCalls.Observed observed, Func<ObservedExchange, CountSlice> hourOf)
    {
        var counted = new HashSet<ApiIdentity>();
        return SliceCounts.Of(observed.Read.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Where(contract => counted.Add(contract.Contract.Api))
            .SelectMany(contract => Slices(contract.Contract, observed, hourOf)));
    }

    /// <summary>The counts of the calls of the contract, hour by hour; none when its comparison fails.</summary>
    private static IReadOnlyList<KeyValuePair<ApiSlice, OperationCounts>> Slices(
        RestContract contract, TrafficCalls.Observed observed, Func<ObservedExchange, CountSlice> hourOf)
    {
        try
        {
            return [.. observed.ForApi(contract.Api)
                .GroupBy(hourOf)
                .Select(hour => KeyValuePair.Create(
                    new ApiSlice(contract.Api, hour.Key),
                    new ComparedCalls(hour.Select(TrafficCalls.Compared)).Count(contract, observed.Decisions)))];
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        {
            return [];
        }
    }
}
