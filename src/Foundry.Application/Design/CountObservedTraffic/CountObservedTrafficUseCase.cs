using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="CountObservedTrafficCommand"/> (FR-102, FR-103, NFR-02): counts the exchanges the replica received
/// since its last pass, by team space and API, the calls per operation, the calls each declared field appears in and the
/// calls per divergence of <c>diff.classifier v1</c>, and keeps these counts, never a value.
/// </summary>
public sealed class CountObservedTrafficUseCase(
    TrafficFlows flows,
    ListObservedExchangesUseCase observedExchanges,
    IPathDecisionJournalGateway pathDecisions,
    IReplicaTrafficCountsRepository counts,
    TimeProvider clock)
{
    private readonly TrafficFlows flows = flows;
    private readonly ListObservedExchangesUseCase observedExchanges = observedExchanges;
    private readonly IPathDecisionJournalGateway pathDecisions = pathDecisions;
    private readonly IReplicaTrafficCountsRepository counts = counts;
    private readonly TimeProvider clock = clock;

    [SuppressMessage("Performance", "CA1822", Justification = "Skeleton of DISTILL: DELIVER gives it its behaviour and its state")]
    public void Handle(CountObservedTrafficCommand command)
    {
    }
}
