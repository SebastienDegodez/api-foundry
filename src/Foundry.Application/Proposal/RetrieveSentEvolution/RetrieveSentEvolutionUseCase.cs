using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>Handles <see cref="RetrieveSentEvolutionQuery"/> for a member of the team space, its agent included: the answer to a proposal, sent again or not.</summary>
public sealed class RetrieveSentEvolutionUseCase(IContractEvolutionRepository evolutions, IUserAuthorization user)
{
    public async Task<SentEvolutionViewModel> HandleAsync(RetrieveSentEvolutionQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        return SentEvolutionViewModel.Of((await evolutions.ProposedByAsync(query.TeamSpaceId, cancellationToken)).First(evolution => evolution.Id == query.Id));
    }
}
