using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of the transitions a team space declares between the states of its resources, in its
/// <c>.foundry/dictionaries/transitions.yaml</c> (E3.5, §14), as plain records. Synchronous while the downstream port it
/// serves is. Implemented by TeamSpaceTransitions of Team context.
/// </summary>
public interface ITeamSpaceTransitions
{
    /// <summary>The transitions the team space declares, in file order, each entry within the bounds of the file (E3.5).</summary>
    TeamTransitions Transitions(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="Transitions"/>.</summary>
    ValueTask<TeamTransitions> TransitionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
