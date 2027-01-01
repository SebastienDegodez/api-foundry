using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectContractEvolutionCommand"/> (FR-204, NFR-02), for a person of the team that owns the API (<see cref="EvolutionsToDecide"/>): no
/// pull request is opened, and the reason is kept for that team space alone.
/// </summary>
public sealed class RejectContractEvolutionUseCase(IApisOfTeamSpace apis, IContractEvolutionRepository evolutions, IDecisionClock clock, IUserAuthorization user)
{
    public async Task HandleAsync(RejectContractEvolutionCommand command, CancellationToken cancellationToken)
    {
        var (space, id, reviewer, reason) = command;
        EvolutionsToDecide.RequireDecider(user, space);
        var evolution = EvolutionsToDecide.Of(await evolutions.AboutAsync(await apis.OwnedByAsync(space, cancellationToken), cancellationToken), id, space, user);
        evolution.Reject(new DecidingTeam(space, new DecisionStamp(reviewer, clock.Now())), reason);
        await evolutions.SaveAsync(evolution, cancellationToken);
    }
}
