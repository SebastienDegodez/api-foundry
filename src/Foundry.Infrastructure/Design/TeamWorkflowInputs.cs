using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Adapter of <see cref="IWorkflowTeamInputsGateway"/>: asks the published use cases of Team context and of Traffic
/// observation. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class TeamWorkflowInputs(
    RetrieveGherkinMappingsUseCase mappings,
    RetrieveTeamLinksUseCase links,
    RetrieveDisabledAlgorithmsUseCase disabled,
    ListObservedExchangesUseCase exchanges) : IWorkflowTeamInputsGateway
{
    public MappedScenarios StepPatterns(TeamSpaceId teamSpaceId) => mappings.Retrieve(new RetrieveGherkinMappingsQuery(teamSpaceId));

    public TeamLinks DeclaredLinks(TeamSpaceId teamSpaceId) => links.Retrieve(new RetrieveTeamLinksQuery(teamSpaceId));

    public DisabledAlgorithms DisabledAlgorithms(TeamSpaceId teamSpaceId) => disabled.Handle(new RetrieveDisabledAlgorithmsQuery(teamSpaceId));

    public IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId) => exchanges.List(teamSpaceId);
}
