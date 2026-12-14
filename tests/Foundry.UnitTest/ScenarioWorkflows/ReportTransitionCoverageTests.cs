using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The transition coverage never fails on its contract (E3.5): one that is not OpenAPI 3.x, or one without lifecycle,
/// reports none on none, whatever the team declares.
/// </summary>
public sealed class ReportTransitionCoverageTests
{
    private static readonly ReportTransitionCoverageQuery Query = new(new TeamSpaceId("orders-team"), new ContractDocument("order-api.proto", "syntax = \"proto3\";"));
    private static readonly Foundry.Infrastructure.Design.TeamWorkflowInputs Team =
        TeamInputs.Of(new TeamSpaceId("orders-team"), new NoLinkFiles(), new InMemoryTeamFolder(), new PaymentsTraffic(), transitions: new DeclaredPendingToCancelled());

    private sealed class NotOpenApi : IWorkflowContractsGateway
    {
        public ValueTask<WorkflowContract> ReadAsync(ContractDocument contract, CancellationToken cancellationToken) =>
            ValueTask.FromResult<WorkflowContract>(Read(contract));

        public WorkflowContract Read(ContractDocument contract) => throw new ContractNotSupportedException(contract.Name);
    }

    private sealed class DeclaredPendingToCancelled : ITeamTransitionFilesGateway
    {
        public IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition> Transitions(TeamSpaceId teamSpaceId) =>
            [new ITeamTransitionFilesGateway.DeclaredTransition("status", "PENDING", "CANCELLED")];

        public ValueTask<IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition>> TransitionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Transitions(teamSpaceId));
    }

    private sealed class NoLinkFiles : ITeamLinkFilesGateway
    {
        public IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink> Links(TeamSpaceId teamSpaceId) => [];

        public ValueTask<IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink>> LinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Links(teamSpaceId));
    }
}
