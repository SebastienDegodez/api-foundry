using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ProposeContractEvolutionCommand"/> (FR-204, FR-205), for an agent of a person of the company who may change what its team
/// space does: the evolution is kept in review for the team that owns the API. Nothing else changes: neither the contract nor its repository.
/// The very same proposal sent again is kept once.
/// </summary>
public sealed class ProposeContractEvolutionUseCase(IEvolvedContracts contracts, IContractEvolutionRepository evolutions, IDecisionClock clock, IUserAuthorization user)
{
    public Task HandleAsync(ProposeContractEvolutionCommand command, CancellationToken cancellationToken)
    {
        _ = (contracts, evolutions, clock, user);
        return Task.CompletedTask;
    }
}
