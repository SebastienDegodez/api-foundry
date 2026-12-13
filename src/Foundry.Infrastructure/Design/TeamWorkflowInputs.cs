using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Adapter of <see cref="IWorkflowTeamInputsGateway"/>: asks the published queries of Team context and of Traffic observation.
/// The composition of the contexts lives here, never in a use case.
/// </summary>
public sealed class TeamWorkflowInputs(
    ITeamSpaceMappings mappings,
    ITeamSpaceLinks links,
    ITeamSpaceTransitions transitions,
    ITeamSpaceSettings settings,
    IObservedTraffic traffic) : IWorkflowTeamInputsGateway
{
    public MappedScenarios StepPatterns(TeamSpaceId teamSpaceId) => mappings.GherkinOf(teamSpaceId);

    public TeamLinks DeclaredLinks(TeamSpaceId teamSpaceId) => links.Links(teamSpaceId);

    public TeamTransitions DeclaredTransitions(TeamSpaceId teamSpaceId) => transitions.Transitions(teamSpaceId);

    public DisabledAlgorithms DisabledAlgorithms(TeamSpaceId teamSpaceId) => settings.DisabledAlgorithmsOf(teamSpaceId);

    public IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId) => traffic.List(teamSpaceId);
}
