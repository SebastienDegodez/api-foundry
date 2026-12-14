using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal and decision's port <see cref="ITrafficWorkflowComposition"/> answered by Test design's published query
/// <see cref="IDesignTrafficWorkflows"/> (E3.1, E3.4): the inputs are translated into its plain records, and the plain records it
/// answers are translated back into the traffic workflow read models of the port (§11 Isolation). Translation only: no decision.
/// </summary>
internal sealed class TrafficWorkflowComposition(IDesignTrafficWorkflows traffic) : ITrafficWorkflowComposition
{
    public TrafficWorkflows Traffic(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation) =>
        ToTraffic(traffic.TrafficWorkflowsOf(
            teamSpaceId,
            new PublishedContractDocument(contract.Name, contract.Content),
            new PublishedCorrelation(correlation.Header, correlation.TraceFallback)));

    public async ValueTask<TrafficWorkflows> TrafficAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation, CancellationToken cancellationToken) =>
        ToTraffic(await traffic.TrafficWorkflowsOfAsync(
            teamSpaceId,
            new PublishedContractDocument(contract.Name, contract.Content),
            new PublishedCorrelation(correlation.Header, correlation.TraceFallback),
            cancellationToken));

    private static TrafficWorkflows ToTraffic(PublishedTrafficWorkflows published) => new(
        published.Workflows.Select(view => new TrafficWorkflows.TrafficWorkflowView(
            PublishedWorkflowTranslation.ToWorkflow(view.Workflow),
            new TrafficWorkflows.JourneyView(
                view.Journey.Correlation,
                view.Journey.Review,
                view.Journey.Sessions,
                view.Journey.TraceSessions,
                view.Journey.Variants.Select(variant => new TrafficWorkflows.VariantView(variant.Operations, variant.Sessions, variant.TraceSessions)).ToValueList()))).ToValueList(),
        published.Unread.Select(PublishedWorkflowTranslation.ToUnread).ToValueList());
}
