using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (E3.1, E3.2, E3.4, §14 H9): the Arazzo workflow of each journey the team space's
/// traffic correlates on this contract, as plain records. Synchronous while the downstream port it serves is. Implemented by
/// <see cref="TrafficWorkflowsOfDesign"/>.
/// </summary>
public interface IDesignTrafficWorkflows
{
    PublishedTrafficWorkflows TrafficWorkflowsOf(TeamSpaceId teamSpaceId, PublishedContractDocument contract, PublishedCorrelation correlation);

    /// <summary>The async twin of <see cref="TrafficWorkflowsOf"/>: the same workflows, composed without blocking.</summary>
    ValueTask<PublishedTrafficWorkflows> TrafficWorkflowsOfAsync(
        TeamSpaceId teamSpaceId, PublishedContractDocument contract, PublishedCorrelation correlation, CancellationToken cancellationToken);
}
