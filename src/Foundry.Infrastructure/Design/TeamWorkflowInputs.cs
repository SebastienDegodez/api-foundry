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
    public ValueTask<MappedScenarios> StepPatternsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => mappings.GherkinOfAsync(teamSpaceId, cancellationToken);

    public ValueTask<TeamLinks> DeclaredLinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => links.LinksAsync(teamSpaceId, cancellationToken);

    public ValueTask<TeamTransitions> DeclaredTransitionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => transitions.TransitionsAsync(teamSpaceId, cancellationToken);

    public ValueTask<DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => settings.DisabledAlgorithmsOfAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<ObservedExchange>> ExchangesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => traffic.ListAsync(teamSpaceId, cancellationToken);
}
