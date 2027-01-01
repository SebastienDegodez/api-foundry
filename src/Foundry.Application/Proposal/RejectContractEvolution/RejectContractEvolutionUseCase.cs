using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectContractEvolutionCommand"/> (FR-204, NFR-02), for a person of the team that owns the API (<see cref="EvolutionsToDecide"/>): no
/// pull request is opened, and the reason is kept for that team space alone.
/// </summary>
#pragma warning disable CS9113, CA1822 // to write
public sealed class RejectContractEvolutionUseCase(IApisOfTeamSpace apis, IContractEvolutionRepository evolutions, IDecisionClock clock, IUserAuthorization user)
{
    public Task HandleAsync(RejectContractEvolutionCommand command, CancellationToken cancellationToken) => Task.CompletedTask;
}
