using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// What a team space brings to the workflows it composes, as published by Team context and Traffic observation: the step
/// patterns it mapped, the links and transitions it declares, the algorithms it switched off and the exchanges it still keeps. Read from
/// this team space only, again on every call (§11 Isolation). Owned by the workflow composition, so that no use case calls
/// the use case of another context: the adapter does.
/// </summary>
public interface IWorkflowTeamInputsGateway
{
    MappedScenarios StepPatterns(TeamSpaceId teamSpaceId);

    TeamLinks DeclaredLinks(TeamSpaceId teamSpaceId);

    TeamTransitions DeclaredTransitions(TeamSpaceId teamSpaceId);

    DisabledAlgorithms DisabledAlgorithms(TeamSpaceId teamSpaceId);

    /// <summary>The exchanges the team space keeps, in the order they were kept.</summary>
    IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="StepPatterns"/>.</summary>
    ValueTask<MappedScenarios> StepPatternsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="DeclaredLinks"/>.</summary>
    ValueTask<TeamLinks> DeclaredLinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="DeclaredTransitions"/>.</summary>
    ValueTask<TeamTransitions> DeclaredTransitionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="DisabledAlgorithms"/>.</summary>
    ValueTask<DisabledAlgorithms> DisabledAlgorithmsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Exchanges"/>.</summary>
    ValueTask<IReadOnlyList<ObservedExchange>> ExchangesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
