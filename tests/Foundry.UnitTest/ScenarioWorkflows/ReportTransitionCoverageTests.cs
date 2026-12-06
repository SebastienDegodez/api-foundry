using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The transition coverage never fails on its contract (E3.5): one that is not OpenAPI 3.x, or one without lifecycle,
/// reports none on none, whatever the team declares. Port of ReportTransitionCoverageTest.java.
/// </summary>
public sealed class ReportTransitionCoverageTests
{
    private static readonly ReportTransitionCoverageQuery Query = new(new TeamSpaceId("orders-team"), new ContractDocument("order-api.proto", "syntax = \"proto3\";"));
    private static readonly RetrieveTeamTransitionsUseCase Declared = new(new DeclaredPendingToCancelled());
    private static readonly RetrieveTeamLinksUseCase NoLink = new(new NoLinkFiles());
    private static readonly RetrieveDisabledAlgorithmsUseCase OffNothing = new(new InMemoryTeamFolder());

    [Fact]
    public void AContractThatIsNotOpenApiReportsNoneOnNone()
    {
        var useCase = new ReportTransitionCoverageUseCase(new NotOpenApi(), NoLink, Declared, OffNothing);

        Assert.Equal(new TransitionCoverage(0, 0, []), useCase.Report(Query));
    }

    [Fact]
    public void AContractWithoutLifecycleReportsNoneOnNone()
    {
        var useCase = new ReportTransitionCoverageUseCase(
            new PreparedWorkflowContracts(() => new WorkflowContract(new WorkflowSource("order-api", "order-api.yaml"), new WorkflowOperations([]))),
            NoLink,
            Declared,
            OffNothing);

        Assert.Equal(TransitionCoverage.None(), useCase.Report(Query));
    }

    private sealed class NotOpenApi : IWorkflowContractsGateway
    {
        public WorkflowContract Read(ContractDocument contract) => throw new ContractNotSupportedException(contract.Name);
    }

    private sealed class DeclaredPendingToCancelled : ITeamTransitionFilesGateway
    {
        public IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition> Transitions(TeamSpaceId teamSpaceId) =>
            [new ITeamTransitionFilesGateway.DeclaredTransition("status", "PENDING", "CANCELLED")];
    }

    private sealed class NoLinkFiles : ITeamLinkFilesGateway
    {
        public IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink> Links(TeamSpaceId teamSpaceId) => [];
    }
}
