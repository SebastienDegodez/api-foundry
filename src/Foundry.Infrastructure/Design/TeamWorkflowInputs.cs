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

    /// <summary>The async twin of <see cref="StepPatterns"/>: the published query of Team context answers as it does.</summary>
    public ValueTask<MappedScenarios> StepPatternsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(StepPatterns(teamSpaceId));

    /// <summary>The async twin of <see cref="DeclaredLinks"/>: the published query of Team context answers as it does.</summary>
    public ValueTask<TeamLinks> DeclaredLinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(DeclaredLinks(teamSpaceId));

    /// <summary>The async twin of <see cref="DeclaredTransitions"/>: the published query of Team context answers as it does.</summary>
    public ValueTask<TeamTransitions> DeclaredTransitionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(DeclaredTransitions(teamSpaceId));

    /// <summary>The async twin of <see cref="DisabledAlgorithms"/>: the published query of Team context answers as it does.</summary>
    public ValueTask<DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(DisabledAlgorithms(teamSpaceId));

    /// <summary>The async twin of <see cref="Exchanges"/>: the exchanges are read through the async published query of Traffic observation.</summary>
    public ValueTask<IReadOnlyList<ObservedExchange>> ExchangesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => traffic.ListAsync(teamSpaceId, cancellationToken);
}
