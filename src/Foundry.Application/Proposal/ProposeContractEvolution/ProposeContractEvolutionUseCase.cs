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
    public async Task HandleAsync(ProposeContractEvolutionCommand command, CancellationToken cancellationToken)
    {
        user.RequireInternalUser();
        user.RequireChange(command.Author.Space);
        var contract = await contracts.InForceAsync(command.Api, user.TeamSpaces(), cancellationToken);
        var inReview = new EvolutionsInReview(command.Api, [.. await evolutions.AboutAsync([command.Api], cancellationToken)]);
        if (inReview.Hold(command.Id))
        {
            return;
        }

        var revision = contract.Words.RevisedBy(command.Request.Edits);
        if (!contracts.IsOf(command.Api, revision.Revised()))
        {
            throw new EvolutionBreaksContractException(command.Api);
        }

        inReview.RequireRoomFor(command.Author.Space);
        var subject = new EvolutionSubject(contract.Api, new EvolutionRationale(command.Request.Reason, revision.Changes()));
        await evolutions.AddAsync(ContractEvolution.Propose(command.Id, new FiledEvolution(command.Author, clock.Now()), subject), cancellationToken);
    }
}
